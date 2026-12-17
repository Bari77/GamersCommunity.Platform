namespace Platform.Consumer.Models;

/// <summary>
/// Turns a source (no <see cref="Kind"/>) or one of its kinds on or off.
/// </summary>
public sealed class SetNotificationPreferenceRequest
{
    /// <summary>
    /// Game of the preference, or null for the platform's own notifications.
    /// </summary>
    public int? IdGame { get; init; }

    public string? Kind { get; init; }

    public bool? IsEnabled { get; init; }
}
