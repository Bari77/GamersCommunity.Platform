using System.Text.Json;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Notifications;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Services;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Notifications;
using Platform.Consumer.Services.Data;
using Platform.Database.Context;
using Platform.Database.Models;
using Serilog.Core;

namespace Platform.Tests.Services.Data;

/// <summary>
/// Games' notifications reach the bell of the users who want them, and each user chooses by game and by kind.
/// </summary>
public sealed class GameNotificationsTests : IDisposable
{
    private static readonly GameManifest Chess = new()
    {
        Slug = "chess-arena",
        Title = "Chess Arena",
        Notifications =
        [
            new GameNotificationTypeManifest { Key = "club_invite", Label = new Dictionary<string, string> { ["en"] = "Club invitations" } },
            new GameNotificationTypeManifest
            {
                Key = "tournament_start",
                Label = new Dictionary<string, string> { ["en"] = "Tournaments" },
                EnabledByDefault = false,
            },
        ],
    };

    private readonly GamersCommunityDbContext _context = new(
        new DbContextOptionsBuilder<GamersCommunityDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private readonly User _alice = NewUser();
    private readonly User _bob = NewUser();
    private readonly Game _game;

    public GameNotificationsTests()
    {
        _game = new Game
        {
            Title = "Chess Arena",
            UrlValue = "/chess-arena",
            Picture = "https://chess.example/logo.png",
            Manifest = IntegrationEventSerializer.Serialize(Chess),
            IdTypeNavigation = new GameType { Entitled = "Board" },
        };
        _context.AddRange(_alice, _bob, _game);
        _context.SaveChanges();
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task Stores_a_declared_kind_for_each_known_recipient_with_a_link_inside_the_game()
    {
        var count = await DispatchAsync(Invite(_alice.PublicId, _bob.PublicId, Guid.NewGuid()));

        Assert.Equal(2, count);
        var stored = await _context.Notifications.AsNoTracking().ToListAsync();
        Assert.All(stored, n =>
        {
            Assert.Equal(_game.Id, n.IdGame);
            Assert.Equal("club_invite", n.Kind);
            Assert.Equal("You are invited", n.Title);
            Assert.Equal("/chess-arena/clubs/7", n.LinkUrl);
            Assert.Equal("Vous êtes invité", JsonDocument.Parse(n.PayloadJson!).RootElement.GetProperty("title").GetProperty("fr").GetString());
        });
    }

    [Fact]
    public async Task Drops_an_undeclared_kind_and_a_withdrawn_or_unknown_game()
    {
        Assert.Equal(0, await DispatchAsync(Invite(_alice.PublicId) with { Kind = "spam" }));
        Assert.Equal(0, await DispatchAsync(Invite(_alice.PublicId), game: "poker-night"));

        _game.IsDisabled = true;
        await _context.SaveChangesAsync();
        Assert.Equal(0, await DispatchAsync(Invite(_alice.PublicId)));
        Assert.Empty(_context.Notifications);
    }

    [Fact]
    public async Task Skips_users_who_turned_the_kind_or_the_game_off_and_follows_defaults()
    {
        await SetAsync(_alice, """{"idGame":GAME,"kind":"club_invite","isEnabled":false}""");
        Assert.Equal(1, await DispatchAsync(Invite(_alice.PublicId, _bob.PublicId)));

        await SetAsync(_bob, """{"idGame":GAME,"isEnabled":false}""");
        await SetAsync(_bob, """{"idGame":GAME,"kind":"club_invite","isEnabled":true}""");
        Assert.Equal(0, await DispatchAsync(Invite(_alice.PublicId, _bob.PublicId)));

        // Off by default: only a user who turned it on gets it.
        await SetAsync(_alice, """{"idGame":GAME,"kind":"tournament_start","isEnabled":true}""");
        Assert.Equal(1, await DispatchAsync(Invite(_alice.PublicId, _bob.PublicId) with { Kind = "tournament_start" }));
    }

    [Fact]
    public async Task Lists_the_platform_then_each_game_with_the_user_choices()
    {
        await SetAsync(_alice, """{"kind":"friend_request","isEnabled":false}""");
        var sources = (await SendAsync("List", _alice)).EnumerateArray().ToList();

        Assert.Equal(2, sources.Count);
        Assert.False(sources[0].TryGetProperty("idGame", out _));
        Assert.False(sources[0].GetProperty("kinds")[0].GetProperty("isEnabled").GetBoolean());
        Assert.Equal(_game.Id, sources[1].GetProperty("idGame").GetInt32());
        Assert.True(sources[1].GetProperty("isEnabled").GetBoolean());
        Assert.Equal("Club invitations", sources[1].GetProperty("kinds")[0].GetProperty("label").GetProperty("en").GetString());
        Assert.False(sources[1].GetProperty("kinds")[1].GetProperty("isEnabled").GetBoolean());
    }

    [Fact]
    public async Task Turning_a_platform_kind_off_silences_it_but_never_sanctions()
    {
        await SetAsync(_alice, """{"isEnabled":false}""");
        var writer = Writer();

        Assert.Null(await writer.CreateAsync(_alice.Id, NotificationKinds.FriendRequest, "t", null, null, null));
        Assert.NotNull(await writer.CreateAsync(_alice.Id, NotificationKinds.Sanction, "t", null, null, null));
        Assert.NotNull(await writer.CreateAsync(_bob.Id, NotificationKinds.FriendRequest, "t", null, null, null));
    }

    [Theory]
    [InlineData("""{"kind":"sanction","isEnabled":false}""")]
    [InlineData("""{"idGame":GAME,"kind":"spam","isEnabled":false}""")]
    [InlineData("""{"idGame":GAME}""")]
    public async Task Refuses_a_preference_that_means_nothing(string data)
    {
        await Assert.ThrowsAsync<BadRequestException>(() => SetAsync(_alice, data));
    }

    [Fact]
    public async Task Keeps_one_row_per_choice_and_needs_a_signed_in_user()
    {
        await SetAsync(_alice, """{"idGame":GAME,"isEnabled":false}""");
        await SetAsync(_alice, """{"idGame":GAME,"isEnabled":true}""");

        Assert.True((await _context.NotificationPreferences.SingleAsync()).IsEnabled);
        await Assert.ThrowsAsync<NotFoundException>(() => SetAsync(_alice, """{"idGame":999,"isEnabled":false}"""));
        await Assert.ThrowsAsync<UnauthorizedException>(() => SendAsync("List", null));
    }

    private static User NewUser() => new()
    {
        IdKeycloak = Guid.NewGuid(),
        PublicId = Guid.NewGuid(),
        Nickname = "Someone",
        Discriminator = "0001",
        AvatarUrl = string.Empty,
    };

    private static GameNotification Invite(params Guid[] recipients) => new()
    {
        Kind = "club_invite",
        Recipients = recipients,
        Title = new Dictionary<string, string> { ["en"] = "You are invited", ["fr"] = "Vous êtes invité" },
        Path = "/clubs/7",
    };

    private NotificationWriter Writer() =>
        new(_context, new NoopRealtimeEventPublisher(), new NotificationPreferenceReader(_context), Logger.None);

    [Fact]
    public async Task An_event_delivered_twice_notifies_once()
    {
        var request = new GameNotificationRequestedEvent { Game = "chess-arena", Notification = Invite(_alice.PublicId) };
        var dispatcher = new GameNotificationDispatcher(_context, Writer(), Logger.None);

        Assert.Equal(1, await dispatcher.DispatchAsync(request, default));
        Assert.Equal(0, await dispatcher.DispatchAsync(request, default));
        Assert.Equal(1, await dispatcher.DispatchAsync(request with { EventId = Guid.NewGuid() }, default));
        Assert.Equal(2, await _context.Notifications.CountAsync());
    }

    [Fact]
    public async Task Tells_the_author_once_why_a_content_was_removed_even_when_the_game_is_withdrawn()
    {
        _game.IsDisabled = true;
        _context.Reports.Add(new Report { PublicId = Guid.NewGuid(), IdReporter = _bob.Id, IdTarget = _alice.Id, Reason = "[Chess chat] “You are a pawn”" });
        await _context.SaveChangesAsync();
        var removal = new GameContentRemovedEvent
        {
            Game = "chess-arena",
            AuthorPlatformUserPublicId = _alice.PublicId,
            Excerpt = "You are a pawn",
            Rule = "harassment",
            Explanation = "Insult",
        };
        var notifier = new ContentRemovalNotifier(_context, Writer(), Logger.None);

        await notifier.NotifyAsync(removal);
        await notifier.NotifyAsync(removal);
        await notifier.NotifyAsync(removal with { EventId = Guid.NewGuid(), Excerpt = "Another one" });
        Assert.Null(await notifier.NotifyAsync(removal with { EventId = Guid.NewGuid(), AuthorPlatformUserPublicId = Guid.NewGuid() }));

        var stored = await _context.Notifications.AsNoTracking().OrderBy(n => n.Id).ToListAsync();
        Assert.Equal(2, stored.Count);
        Assert.All(stored, n => Assert.Equal((_alice.Id, NotificationKinds.ContentRemoved), (n.IdUser, n.Kind)));
        var payload = JsonDocument.Parse(stored[0].PayloadJson!).RootElement;
        Assert.Equal("harassment", payload.GetProperty("rule").GetString());
        Assert.Equal("Insult", payload.GetProperty("explanation").GetString());
        Assert.True(payload.GetProperty("reported").GetBoolean());
        Assert.False(JsonDocument.Parse(stored[1].PayloadJson!).RootElement.GetProperty("reported").GetBoolean());
        Assert.DoesNotContain(_bob.PublicId.ToString(), stored[0].PayloadJson!, StringComparison.Ordinal);
    }

    private Task<int> DispatchAsync(GameNotification notification, string game = "chess-arena") =>
        new GameNotificationDispatcher(_context, Writer(), Logger.None)
            .DispatchAsync(new GameNotificationRequestedEvent { Game = game, Notification = notification }, default);

    private Task<JsonElement> SetAsync(User user, string data) =>
        SendAsync("Set", user, data.Replace("GAME", _game.Id.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal));

    private async Task<JsonElement> SendAsync(string action, User? caller, string? data = null)
    {
        IBusService service = new NotificationPreferencesService(_context);
        using var document = JsonDocument.Parse(await service.HandleAsync(new BusMessage
        {
            Type = BusServiceTypeEnum.DATA,
            Resource = "NotificationPreferences",
            Action = action,
            Caller = caller is null ? null : new CallerIdentity { Subject = caller.IdKeycloak.ToString() },
            Data = data,
        }));
        return document.RootElement.Clone();
    }
}
