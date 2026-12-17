namespace Platform.Consumer.Models;

/// <summary>
/// Notifications a user can turn on or off, grouped by source: the platform first, then each game that declares some.
/// </summary>
public sealed class NotificationSourcePreferencesDto
{
    /// <summary>
    /// Game of the section, or null for the platform's own notifications.
    /// </summary>
    public int? IdGame { get; init; }

    /// <summary>
    /// Root of the game in the shell (e.g. <c>/world-of-warcraft</c>), or null for the platform.
    /// </summary>
    public string? UrlValue { get; init; }

    public string? Title { get; init; }

    public string? LogoUrl { get; init; }

    /// <summary>
    /// False when the user turned the whole source off.
    /// </summary>
    public bool IsEnabled { get; init; }

    public IReadOnlyList<NotificationKindPreferenceDto> Kinds { get; init; } = [];
}
