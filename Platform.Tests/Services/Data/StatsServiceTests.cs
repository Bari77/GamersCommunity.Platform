using System.Text.Json;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Hosting;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Services;
using GamersCommunity.Core.Stats;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Integration;
using Platform.Consumer.Services.Data;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Tests.Services.Data;

public sealed class StatsServiceTests : IGameStatsReader, IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 14, 15, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);

    private readonly GamersCommunityDbContext _context = new(
        new DbContextOptionsBuilder<GamersCommunityDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private readonly Dictionary<string, IReadOnlyList<GameStat>> _answers = [];

    private readonly Guid _admin = Guid.NewGuid();
    private readonly Guid _moderator = Guid.NewGuid();

    public StatsServiceTests()
    {
        _context.Users.AddRange(
            NewUser(1, _admin, Now.AddDays(-400), new SiteRole { Code = "admin" }),
            NewUser(2, _moderator, Now.AddDays(-400), new SiteRole { Code = "moderator" }));
        _context.SaveChanges();
    }

    public void Dispose() => _context.Dispose();

    Task<IReadOnlyList<GameStat>?> IGameStatsReader.ReadAsync(string queue, CancellationToken ct) =>
        Task.FromResult(_answers.TryGetValue(queue, out var stats) ? stats : null);

    [Fact]
    public async Task Only_an_admin_reads_the_dashboard()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => SendAsync(_moderator));
        await Assert.ThrowsAsync<UnauthorizedException>(() => SendAsync(null));
    }

    [Fact]
    public async Task Counts_signups_and_distinct_active_users_by_window()
    {
        _context.Users.AddRange(NewUser(3, Guid.NewGuid(), Now.AddDays(-2)), NewUser(4, Guid.NewGuid(), Now.AddDays(-20)));
        _context.UserActivityDays.AddRange(
            Active(1, Today), Active(1, Today.AddDays(-1)), Active(3, Today.AddDays(-2)),
            Active(4, Today.AddDays(-20)), Active(2, Today.AddDays(-45)));
        await _context.SaveChangesAsync();

        var community = (await SendAsync(_admin)).GetProperty("community");

        Assert.Equal(4, community.GetProperty("users").GetInt32());
        Assert.Equal(1, community.GetProperty("newUsers7Days").GetInt32());
        Assert.Equal(2, community.GetProperty("newUsers30Days").GetInt32());
        Assert.Equal(1, community.GetProperty("activeToday").GetInt32());
        Assert.Equal(2, community.GetProperty("active7Days").GetInt32());
        Assert.Equal(3, community.GetProperty("active30Days").GetInt32());
    }

    [Fact]
    public async Task Retention_counts_the_cohort_users_who_came_back_after_the_delay()
    {
        // Signed up 10 days ago: in the 7-day cohort. One came back on day 8, the other only on day 3.
        _context.Users.AddRange(NewUser(3, Guid.NewGuid(), Now.AddDays(-10)), NewUser(4, Guid.NewGuid(), Now.AddDays(-10)));
        _context.UserActivityDays.AddRange(
            Active(3, Today.AddDays(-10)), Active(3, Today.AddDays(-2)),
            Active(4, Today.AddDays(-10)), Active(4, Today.AddDays(-7)));
        await _context.SaveChangesAsync();

        var community = (await SendAsync(_admin)).GetProperty("community");

        var retention = community.GetProperty("retention7Days");
        Assert.Equal(2, retention.GetProperty("cohort").GetInt32());
        Assert.Equal(1, retention.GetProperty("retained").GetInt32());
        Assert.Equal(50, retention.GetProperty("rate").GetDouble());
        Assert.False(community.GetProperty("retention30Days").TryGetProperty("rate", out _));
    }

    [Fact]
    public async Task Lists_the_last_thirty_days_oldest_first()
    {
        _context.Users.Add(NewUser(3, Guid.NewGuid(), Now.AddHours(-1)));
        _context.UserActivityDays.AddRange(Active(1, Today), Active(3, Today), Active(1, Today.AddDays(-29)), Active(1, Today.AddDays(-30)));
        await _context.SaveChangesAsync();

        var days = (await SendAsync(_admin)).GetProperty("days").EnumerateArray().ToList();

        Assert.Equal(30, days.Count);
        Assert.Equal(Today.AddDays(-29).ToString("yyyy-MM-dd"), days[0].GetProperty("day").GetString());
        Assert.Equal(1, days[0].GetProperty("active").GetInt32());
        Assert.Equal(2, days[^1].GetProperty("active").GetInt32());
        Assert.Equal(1, days[^1].GetProperty("signups").GetInt32());
    }

    [Fact]
    public async Task Measures_the_median_time_to_decide_a_report()
    {
        _context.Reports.AddRange(
            Report(1, "actioned", Now.AddDays(-3), Now.AddDays(-3).AddHours(2)),
            Report(2, "dismissed", Now.AddDays(-3), Now.AddDays(-3).AddHours(4)),
            Report(3, "actioned", Now.AddDays(-3), Now.AddDays(-3).AddHours(30)),
            Report(4, "open", Now.AddDays(-1), Now.AddDays(-1)),
            Report(5, "actioned", Now.AddDays(-90), Now.AddDays(-60)));
        await _context.SaveChangesAsync();

        var moderation = (await SendAsync(_admin)).GetProperty("moderation");

        Assert.Equal(1, moderation.GetProperty("openReports").GetInt32());
        Assert.Equal(4, moderation.GetProperty("reports30Days").GetInt32());
        Assert.Equal(3, moderation.GetProperty("handled30Days").GetInt32());
        Assert.Equal(4, moderation.GetProperty("medianHandlingHours").GetDouble());
    }

    [Fact]
    public async Task Shows_what_each_enabled_game_reports_and_which_did_not_answer()
    {
        AddGame(1, "Chess Arena", "chess-arena");
        AddGame(2, "Go Club", "go-club");
        AddGame(3, "Retired", "retired", disabled: true);
        await _context.SaveChangesAsync();
        _answers["chessarena_queue"] =
        [
            new GameStat { Key = "clubs", Label = new Dictionary<string, string> { ["en"] = "Clubs" }, Value = 4, Last30Days = 1 },
        ];

        var games = (await SendAsync(_admin)).GetProperty("games").EnumerateArray().ToList();

        Assert.Equal(["Chess Arena", "Go Club"], games.Select(g => g.GetProperty("title").GetString()));
        Assert.True(games[0].GetProperty("available").GetBoolean());
        Assert.Equal("clubs", games[0].GetProperty("stats")[0].GetProperty("key").GetString());
        Assert.Equal("count", games[0].GetProperty("stats")[0].GetProperty("unit").GetString());
        Assert.False(games[1].GetProperty("available").GetBoolean());
        Assert.Empty(games[1].GetProperty("stats").EnumerateArray());
    }

    [Fact]
    public async Task Shows_the_version_of_each_microservice()
    {
        AddGame(1, "Chess Arena", "chess-arena", version: "0.1.3");
        AddGame(2, "Go Club", "go-club");
        await _context.SaveChangesAsync();

        var dashboard = await SendAsync(_admin);
        var games = dashboard.GetProperty("games").EnumerateArray().ToList();

        Assert.Equal(ServiceVersion.Current, dashboard.TryGetProperty("platformVersion", out var platform) ? platform.GetString() : null);
        Assert.Equal("0.1.3", games[0].GetProperty("version").GetString());
        Assert.Equal(Now.AddMinutes(-3), games[0].GetProperty("lastSeenAt").GetDateTime());
        Assert.False(games[1].TryGetProperty("version", out var unknown) && unknown.ValueKind != JsonValueKind.Null);
    }

    private void AddGame(int id, string title, string slug, bool disabled = false, string? version = null)
    {
        var manifest = new GameManifest { Slug = slug, Title = title, Genre = "Board", Version = version };
        _context.Games.Add(new Game
        {
            Id = id,
            Title = title,
            UrlValue = "/" + slug,
            Picture = "logo.png",
            IdType = 1,
            IsDisabled = disabled,
            Manifest = IntegrationEventSerializer.Serialize(manifest),
            LastSeenAt = Now.AddMinutes(-3),
        });
    }

    private static User NewUser(int id, Guid keycloak, DateTime created, SiteRole? role = null) => new()
    {
        Id = id,
        IdKeycloak = keycloak,
        PublicId = Guid.NewGuid(),
        Nickname = $"User{id}",
        Discriminator = "0001",
        AvatarUrl = string.Empty,
        CreationDate = created,
        ModificationDate = created,
        UserSiteRoles = role is null ? [] : [new UserSiteRole { IdSiteRoleNavigation = role }],
    };

    private static UserActivityDay Active(int user, DateOnly day) => new() { IdUser = user, Day = day };

    private static Report Report(int id, string status, DateTime created, DateTime modified) => new()
    {
        Id = id,
        IdReporter = 1,
        IdTarget = 2,
        Reason = "spam",
        Status = status,
        CreationDate = created,
        ModificationDate = modified,
    };

    private async Task<JsonElement> SendAsync(Guid? caller)
    {
        IBusService service = new StatsService(_context, this, new FixedClock(Now));
        using var document = JsonDocument.Parse(await service.HandleAsync(new BusMessage
        {
            Type = BusServiceTypeEnum.DATA,
            Resource = "Stats",
            Action = "Dashboard",
            Caller = caller is null ? null : new CallerIdentity { Subject = caller.ToString() },
        }));
        return document.RootElement.Clone();
    }

    private sealed class FixedClock(DateTime now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(now);
    }
}
