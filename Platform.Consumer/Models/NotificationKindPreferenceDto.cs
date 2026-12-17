namespace Platform.Consumer.Models;

/// <summary>
/// One kind of notification of a source, and whether it reaches the user.
/// </summary>
public sealed class NotificationKindPreferenceDto
{
    public required string Key { get; init; }

    /// <summary>
    /// Name by language code, from the game's manifest. Null for a platform kind: the shell names those itself.
    /// </summary>
    public IReadOnlyDictionary<string, string>? Label { get; init; }

    public IReadOnlyDictionary<string, string>? Description { get; init; }

    public bool IsEnabled { get; init; }

    public bool EnabledByDefault { get; init; }
}
