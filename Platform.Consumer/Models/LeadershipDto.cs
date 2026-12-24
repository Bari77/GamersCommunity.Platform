namespace Platform.Consumer.Models;

/// <summary>
/// A guild or team the player leads in a game, shown before they delete their account.
/// </summary>
public sealed class LeadershipDto
{
    public string Game { get; init; } = "";

    public string Group { get; init; } = "";

    /// <summary>Next leader, or null when the group is disbanded.</summary>
    public string? Successor { get; init; }
}
