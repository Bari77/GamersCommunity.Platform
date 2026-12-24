namespace Platform.Consumer.Models;

/// <summary>
/// What the deletion window needs to know before the player confirms.
/// </summary>
public sealed class AccountDeletionPreviewDto
{
    /// <summary>False when the player only signs in with Google, and confirms with it.</summary>
    public bool HasPassword { get; init; }

    public IReadOnlyList<LeadershipDto> Leaderships { get; init; } = [];

    /// <summary>Games that did not answer: the player may lead a group there too.</summary>
    public IReadOnlyList<string> UnavailableGames { get; init; } = [];
}
