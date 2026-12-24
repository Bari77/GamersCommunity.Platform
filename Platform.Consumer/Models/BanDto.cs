namespace Platform.Consumer.Models;

/// <summary>
/// The ban in force, as its player reads it. The moderator is not named.
/// </summary>
public sealed class BanDto
{
    public string Nickname { get; init; } = "";

    public string Discriminator { get; init; } = "";

    public string Reason { get; init; } = "";

    public string? Rule { get; init; }

    public DateTime BeginDate { get; init; }

    /// <summary>
    /// Null when the ban has no end.
    /// </summary>
    public DateTime? EndDate { get; init; }
}
