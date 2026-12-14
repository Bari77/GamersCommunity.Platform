using GamersCommunity.Core.Stats;

namespace Platform.Consumer.Models;

/// <summary>
/// Figures of the administration dashboard (<c>/moderation/stats</c>). Every "30 days" figure ends at
/// <see cref="GeneratedAt"/>.
/// </summary>
public sealed class StatsDashboardDto
{
    public DateTime GeneratedAt { get; init; }

    /// <summary>
    /// Version of the Platform consumer that computed the figures, or null when unknown (outside an image).
    /// </summary>
    public string? PlatformVersion { get; init; }

    public required CommunityStatsDto Community { get; init; }

    /// <summary>
    /// The last 30 UTC days, oldest first, today included.
    /// </summary>
    public required IReadOnlyList<StatsDayDto> Days { get; init; }

    public required ModerationStatsDto Moderation { get; init; }

    public required SocialStatsDto Social { get; init; }

    /// <summary>
    /// Enabled games, each with the figures it reported, or unavailable.
    /// </summary>
    public required IReadOnlyList<GameStatsDto> Games { get; init; }
}

public sealed class CommunityStatsDto
{
    public int Users { get; init; }

    public int NewUsers7Days { get; init; }

    public int NewUsers30Days { get; init; }

    public int ActiveToday { get; init; }

    public int Active7Days { get; init; }

    public int Active30Days { get; init; }

    public required RetentionDto Retention7Days { get; init; }

    public required RetentionDto Retention30Days { get; init; }
}

/// <summary>
/// Share of a signup cohort that came back at least once N days or more after signing up.
/// </summary>
public sealed class RetentionDto
{
    /// <summary>
    /// Users who signed up between N + 30 and N days ago.
    /// </summary>
    public int Cohort { get; init; }

    public int Retained { get; init; }

    /// <summary>
    /// Percentage between 0 and 100, or null when the cohort is empty.
    /// </summary>
    public double? Rate { get; init; }
}

public sealed class StatsDayDto
{
    public DateOnly Day { get; init; }

    public int Signups { get; init; }

    public int Active { get; init; }
}

public sealed class ModerationStatsDto
{
    public int OpenReports { get; init; }

    public int Reports30Days { get; init; }

    public int Handled30Days { get; init; }

    /// <summary>
    /// Median time between a report and its decision, over the reports decided in the last 30 days, in hours.
    /// </summary>
    public double? MedianHandlingHours { get; init; }
}

public sealed class SocialStatsDto
{
    public int Posts30Days { get; init; }

    public int Messages30Days { get; init; }

    public int FriendRequests30Days { get; init; }
}

public sealed class GameStatsDto
{
    public int Id { get; init; }

    public required string Title { get; init; }

    public required string UrlValue { get; init; }

    public required string LogoUrl { get; init; }

    /// <summary>
    /// Address of the game's front, which the logo is relative to.
    /// </summary>
    public string? FrontUrl { get; init; }

    /// <summary>
    /// False when the game did not answer: its microservice is stopped or failed.
    /// </summary>
    public bool Available { get; init; }

    /// <summary>
    /// Version of the game's microservice, from its last announcement; null when it did not tell it.
    /// </summary>
    public string? Version { get; init; }

    /// <summary>
    /// Last announcement of the game, to the minute.
    /// </summary>
    public DateTime? LastSeenAt { get; init; }

    public IReadOnlyList<GameStat> Stats { get; init; } = [];
}
