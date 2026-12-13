using System.Text.Json;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Services;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Integration;
using Platform.Consumer.Services.Data;
using Platform.Database.Context;
using Platform.Database.Models;
using Serilog.Core;

namespace Platform.Tests.Services.Data;

public sealed class GamesServiceTests : IIntegrationEventPublisher, IDisposable
{
    private static readonly GameManifest Chess = new()
    {
        Slug = "chess-arena",
        Title = "Chess Arena",
        Genre = "Board",
        Front = new GameFrontManifest
        {
            Url = "https://chess.example",
            Remote = "chessArena",
            Export = "chessArenaRoutes",
            Logo = "logo.png",
        },
        Navigation = [new GameLinkManifest { Path = "/clubs", Label = new Dictionary<string, string> { ["en"] = "Clubs" } }],
        Resources = [new GameResourceManifest { Name = "Clubs", Public = ["Get"] }],
    };

    private readonly GamersCommunityDbContext _context = new(
        new DbContextOptionsBuilder<GamersCommunityDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private readonly List<IReadOnlyList<string>> _catalogs = [];

    private readonly Guid _admin = Guid.NewGuid();
    private readonly Guid _player = Guid.NewGuid();

    public GamesServiceTests()
    {
        _context.Users.AddRange(NewUser(_player), NewUser(_admin, new SiteRole { Code = "admin" }));
        _context.SaveChanges();
    }

    private GameCatalogPublisher Catalog => new(_context, this, Logger.None);

    public void Dispose() => _context.Dispose();

    Task IIntegrationEventPublisher.PublishAsync(string exchange, IntegrationEvent integrationEvent, CancellationToken ct)
    {
        Assert.Equal(IntegrationExchanges.GameCatalog, exchange);
        _catalogs.Add(Assert.IsType<GameCatalogEvent>(integrationEvent).EnabledGameIds);
        return Task.CompletedTask;
    }

    [Fact]
    public async Task A_new_game_is_listed_with_its_roles_and_opened()
    {
        await RegisterAsync(Chess);

        var game = Assert.Single((await SendAsync("List")).EnumerateArray());
        Assert.Equal("/chess-arena", game.GetProperty("urlValue").GetString());
        Assert.Equal("https://chess.example/logo.png", game.GetProperty("logoUrl").GetString());
        Assert.Equal("chessArena", game.GetProperty("front").GetProperty("remote").GetString());
        Assert.Equal("Clubs", game.GetProperty("navigation")[0].GetProperty("label").GetProperty("en").GetString());
        Assert.Equal("Board", (await _context.GameTypes.SingleAsync()).Entitled);
        Assert.Equal(["admin", "member", "moderator"], await _context.GameRoles.Select(r => r.Code).Order().ToListAsync());
        Assert.Equal(["chessarena"], Assert.Single(_catalogs));
    }

    [Fact]
    public async Task Announcing_again_updates_the_game_without_duplicating_anything()
    {
        await RegisterAsync(Chess);
        await RegisterAsync(Chess);
        Assert.Single(_catalogs);

        await RegisterAsync(Chess with { Title = "Chess Arena 2" });

        Assert.Equal("Chess Arena 2", (await _context.Games.SingleAsync()).Title);
        Assert.Equal(3, await _context.GameRoles.CountAsync());
        Assert.Equal(1, await _context.GameTypes.CountAsync());
    }

    [Fact]
    public async Task A_row_from_before_the_registration_is_adopted()
    {
        _context.Games.Add(new Game { Id = 7, Title = "Old", UrlValue = "/chess-arena", Picture = "old", IdTypeNavigation = new GameType { Entitled = "Old" } });
        await _context.SaveChangesAsync();
        Assert.Empty((await SendAsync("List")).EnumerateArray());

        await RegisterAsync(Chess);

        Assert.Equal(7, (await SendAsync("List"))[0].GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task A_withdrawn_game_stays_out_even_if_it_keeps_running()
    {
        await RegisterAsync(Chess);
        var id = (await _context.Games.SingleAsync()).Id;

        var updated = await SendAsync("Update", _admin, id, """{"isDisabled":true}""");
        await RegisterAsync(Chess with { Title = "Chess Arena 2" });

        Assert.True(updated.GetProperty("isDisabled").GetBoolean());
        Assert.Empty((await SendAsync("List")).EnumerateArray());
        Assert.All(_catalogs.Skip(1), Assert.Empty);
        Assert.Equal(3, _catalogs.Count);
        Assert.True(Assert.Single((await SendAsync("StaffList", _admin)).EnumerateArray()).GetProperty("isDisabled").GetBoolean());

        await SendAsync("Update", _admin, id, """{"isDisabled":false}""");

        Assert.Single((await SendAsync("List")).EnumerateArray());
        Assert.Equal(["chessarena"], _catalogs[^1]);
    }

    [Theory]
    [InlineData("StaffList")]
    [InlineData("Update")]
    public async Task Only_administrators_manage_games(string action)
    {
        await RegisterAsync(Chess);
        var id = (await _context.Games.SingleAsync()).Id;

        await Assert.ThrowsAsync<ForbiddenException>(() => SendAsync(action, _player, id, """{"isDisabled":true}"""));
        await Assert.ThrowsAsync<UnauthorizedException>(() => SendAsync(action, null, id, """{"isDisabled":true}"""));

        Assert.False((await _context.Games.SingleAsync()).IsDisabled);
    }

    [Fact]
    public async Task An_update_must_say_what_to_change()
    {
        await RegisterAsync(Chess);
        var id = (await _context.Games.SingleAsync()).Id;

        await Assert.ThrowsAsync<BadRequestException>(() => SendAsync("Update", _admin, id, "{}"));
        await Assert.ThrowsAsync<NotFoundException>(() => SendAsync("Update", _admin, id + 1, """{"isDisabled":true}"""));
    }

    [Fact]
    public async Task Invalid_or_conflicting_games_are_refused()
    {
        await RegisterAsync(Chess with { Slug = "platform" });
        await RegisterAsync(Chess with { Resources = [new GameResourceManifest { Name = "Clubs", Public = ["Delete"] }] });
        Assert.Empty(_context.Games);

        await RegisterAsync(Chess);
        await RegisterAsync(Chess with { Slug = "chessarena" });

        Assert.Equal("/chess-arena", (await _context.Games.SingleAsync()).UrlValue);
    }

    private static User NewUser(Guid keycloak, SiteRole? role = null) => new()
    {
        IdKeycloak = keycloak,
        PublicId = Guid.NewGuid(),
        Nickname = "Someone",
        Discriminator = "0001",
        AvatarUrl = string.Empty,
        UserSiteRoles = role is null ? [] : [new UserSiteRole { IdSiteRoleNavigation = role }],
    };

    private Task RegisterAsync(GameManifest manifest) =>
        new GameRegistry(_context, Catalog, Logger.None).RegisterAsync(manifest, default);

    private async Task<JsonElement> SendAsync(string action, Guid? caller = null, int? id = null, string? data = null)
    {
        IBusService service = new GamesService(_context, Catalog);
        using var document = JsonDocument.Parse(await service.HandleAsync(new BusMessage
        {
            Type = BusServiceTypeEnum.DATA,
            Resource = "Games",
            Action = action,
            Id = id,
            Data = data,
            Caller = caller is null ? null : new CallerIdentity { Subject = caller.ToString() },
        }));
        return document.RootElement.Clone();
    }
}
