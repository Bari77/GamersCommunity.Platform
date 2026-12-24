using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Hosting;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using GamersCommunity.Core.Stats;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Integration;
using Platform.Consumer.Models;
using Platform.Consumer.Security;
using Platform.Database.Context;

namespace Platform.Consumer.Services.Data;

/// <summary>
/// Administration dashboard: the Platform's own figures, read from its database, and the figures each enabled
/// game reports about itself. Admins only.
/// </summary>
public class StatsService(GamersCommunityDbContext context, IGameStatsReader games, TimeProvider clock) : IBusService
{
    private const int WindowDays = 30;

    BusServiceTypeEnum IBusService.Type => BusServiceTypeEnum.DATA;

    public string Resource => "Stats";

    public async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default) =>
        message.Action.ToUpperInvariant() switch
        {
            "DASHBOARD" => JsonSafe.Serialize(await DashboardAsync(message, ct)),
            _ => throw new InternalServerErrorException("ACTION_NOT_IMPLEMENTED", $"Action {message.Action} not implemented"),
        };

    private async Task<StatsDashboardDto> DashboardAsync(BusMessage message, CancellationToken ct)
    {
        await CallerAuth.RequireSiteRoleAsync(context, message, SiteRoleCodes.Admin, ct);

        var now = clock.GetUtcNow().UtcDateTime;

        // The games answer over the bus while the database is read. The context is not thread-safe, so the
        // games are listed first and only the bus calls overlap the queries below.
        var gameStats = GamesAsync(await EnabledGamesAsync(ct), ct);

        var dashboard = new StatsDashboardDto
        {
            GeneratedAt = now,
            PlatformVersion = ServiceVersion.Current,
            Community = await CommunityAsync(now, ct),
            Days = await DaysAsync(now, ct),
            Moderation = await ModerationAsync(now, ct),
            Social = await SocialAsync(now, ct),
            Games = await gameStats,
        };
        return dashboard;
    }

    private async Task<CommunityStatsDto> CommunityAsync(DateTime now, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(now);
        var users = context.Users.AsNoTracking().Where(u => u.DeletedAt == null);
        var activity = context.UserActivityDays.AsNoTracking();

        return new CommunityStatsDto
        {
            Users = await users.CountAsync(ct),
            NewUsers7Days = await users.CountAsync(u => u.CreationDate >= now.AddDays(-7), ct),
            NewUsers30Days = await users.CountAsync(u => u.CreationDate >= now.AddDays(-WindowDays), ct),
            ActiveToday = await activity.Where(a => a.Day == today).Select(a => a.IdUser).Distinct().CountAsync(ct),
            Active7Days = await activity.Where(a => a.Day > today.AddDays(-7)).Select(a => a.IdUser).Distinct().CountAsync(ct),
            Active30Days = await activity.Where(a => a.Day > today.AddDays(-WindowDays)).Select(a => a.IdUser).Distinct().CountAsync(ct),
            Retention7Days = await RetentionAsync(now, 7, ct),
            Retention30Days = await RetentionAsync(now, 30, ct),
        };
    }

    /// <summary>
    /// Users who signed up between <paramref name="days"/> + 30 and <paramref name="days"/> days ago, and how many
    /// of them were active at least once <paramref name="days"/> days or more after their signup day.
    /// </summary>
    private async Task<RetentionDto> RetentionAsync(DateTime now, int days, CancellationToken ct)
    {
        var to = now.AddDays(-days);
        var from = to.AddDays(-WindowDays);
        var cohort = context.Users.AsNoTracking().Where(u => u.CreationDate >= from && u.CreationDate < to);

        var size = await cohort.CountAsync(ct);
        var retained = await cohort.CountAsync(
            u => u.ActivityDays.Any(a => a.Day >= DateOnly.FromDateTime(u.CreationDate).AddDays(days)),
            ct);

        return new RetentionDto
        {
            Cohort = size,
            Retained = retained,
            Rate = size == 0 ? null : Math.Round(100.0 * retained / size, 1),
        };
    }

    private async Task<List<StatsDayDto>> DaysAsync(DateTime now, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(now);
        var first = today.AddDays(-(WindowDays - 1));
        var firstInstant = first.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var active = await context.UserActivityDays.AsNoTracking()
            .Where(a => a.Day >= first)
            .GroupBy(a => a.Day)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Day, g => g.Count, ct);

        var signupDates = await context.Users.AsNoTracking()
            .Where(u => u.CreationDate >= firstInstant)
            .Select(u => u.CreationDate)
            .ToListAsync(ct);
        var signups = signupDates.CountBy(DateOnly.FromDateTime).ToDictionary();

        return [.. Enumerable.Range(0, WindowDays).Select(i =>
        {
            var day = first.AddDays(i);
            return new StatsDayDto
            {
                Day = day,
                Signups = signups.GetValueOrDefault(day),
                Active = active.GetValueOrDefault(day),
            };
        })];
    }

    private async Task<ModerationStatsDto> ModerationAsync(DateTime now, CancellationToken ct)
    {
        var since = now.AddDays(-WindowDays);
        var reports = context.Reports.AsNoTracking();

        // A report is decided when it leaves "open"; its modification date is then the decision.
        var handled = await reports
            .Where(r => r.Status != ReportStatuses.Open && r.ModificationDate >= since)
            .Select(r => new { r.CreationDate, r.ModificationDate })
            .ToListAsync(ct);

        return new ModerationStatsDto
        {
            OpenReports = await reports.CountAsync(r => r.Status == ReportStatuses.Open, ct),
            Reports30Days = await reports.CountAsync(r => r.CreationDate >= since, ct),
            Handled30Days = handled.Count,
            MedianHandlingHours = Median([.. handled.Select(r => (r.ModificationDate - r.CreationDate).TotalHours)]),
        };
    }

    private async Task<SocialStatsDto> SocialAsync(DateTime now, CancellationToken ct)
    {
        var since = now.AddDays(-WindowDays);
        return new SocialStatsDto
        {
            Posts30Days = await context.Posts.AsNoTracking().CountAsync(p => p.CreationDate >= since, ct),
            Messages30Days = await context.Messages.AsNoTracking().CountAsync(m => m.CreationDate >= since, ct),
            FriendRequests30Days = await context.Friends.AsNoTracking().CountAsync(f => f.CreationDate >= since, ct),
        };
    }

    private async Task<List<EnabledGame>> EnabledGamesAsync(CancellationToken ct)
    {
        var rows = await context.Games.AsNoTracking()
            .Where(g => !g.IsDisabled && g.Manifest != null)
            .OrderBy(g => g.Title)
            .Select(g => new { g.Id, g.Title, g.UrlValue, g.Picture, g.Manifest, g.LastSeenAt })
            .ToListAsync(ct);

        return [.. rows.Select(g =>
        {
            var manifest = IntegrationEventSerializer.Deserialize<GameManifest>(g.Manifest!);
            return new EnabledGame(g.Id, g.Title, g.UrlValue, g.Picture, manifest?.Front.Url, manifest?.Queue, manifest?.Version, g.LastSeenAt);
        })];
    }

    private async Task<List<GameStatsDto>> GamesAsync(List<EnabledGame> enabled, CancellationToken ct)
    {
        var answers = await Task.WhenAll(enabled.Select(g =>
            g.Queue is null ? Task.FromResult<IReadOnlyList<GameStat>?>(null) : games.ReadAsync(g.Queue, ct)));

        return [.. enabled.Select((g, i) => new GameStatsDto
        {
            Id = g.Id,
            Title = g.Title,
            UrlValue = g.UrlValue,
            LogoUrl = g.LogoUrl,
            FrontUrl = g.FrontUrl,
            Available = answers[i] is not null,
            Version = g.Version,
            LastSeenAt = g.LastSeenAt,
            Stats = answers[i] ?? [],
        })];
    }

    private static double? Median(List<double> values)
    {
        if (values.Count == 0)
            return null;

        values.Sort();
        var middle = values.Count / 2;
        var median = values.Count % 2 == 1 ? values[middle] : (values[middle - 1] + values[middle]) / 2;
        return Math.Round(median, 1);
    }

    private sealed record EnabledGame(
        int Id,
        string Title,
        string UrlValue,
        string LogoUrl,
        string? FrontUrl,
        string? Queue,
        string? Version,
        DateTime? LastSeenAt);
}
