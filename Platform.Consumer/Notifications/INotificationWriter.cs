using Platform.Database.Models;

namespace Platform.Consumer.Notifications;

/// <summary>
/// Stores notifications and pushes them to the shell. A user who turned the kind off gets nothing (null).
/// </summary>
public interface INotificationWriter
{
    Task<Notification?> CreateAsync(
        int idUser,
        string kind,
        string title,
        string? body,
        string? linkUrl,
        object? payload,
        CancellationToken ct = default);

    Task<Notification?> UpsertUnreadAsync(
        int idUser,
        string kind,
        string peerToken,
        string title,
        string? body,
        string? linkUrl,
        object payload,
        CancellationToken ct = default);

    /// <summary>
    /// Stores one notification of a game for each user who wants that kind, and pushes them.
    /// </summary>
    /// <returns>The stored notifications.</returns>
    Task<IReadOnlyList<Notification>> CreateForGameAsync(
        int idGame,
        bool enabledByDefault,
        IReadOnlyCollection<int> idUsers,
        string kind,
        string title,
        string? body,
        string? linkUrl,
        object? payload,
        CancellationToken ct = default);
}
