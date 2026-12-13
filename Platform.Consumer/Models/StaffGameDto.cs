namespace Platform.Consumer.Models;

/// <summary>
/// Registered game as seen by an administrator, open or not.
/// </summary>
public sealed class StaffGameDto
{
    public int Id { get; init; }

    public required string Title { get; init; }

    public required string UrlValue { get; init; }

    public required string LogoUrl { get; init; }

    /// <summary>
    /// Address of the front the game announced, <c>null</c> while it never did.
    /// </summary>
    public string? FrontUrl { get; init; }

    public required string Genre { get; init; }

    public DateTime? LastSeenAt { get; init; }

    public bool IsDisabled { get; init; }
}
