using Platform.Consumer.Notifications;
using Platform.Database.Models;

namespace Platform.Tests.Services.Data;

/// <summary>
/// Keeps who was told what.
/// </summary>
internal sealed class RecordingNotificationWriter : INotificationWriter
{
    public List<(int IdUser, string Kind, string Title)> Sent { get; } = [];

    public Task<Notification?> CreateAsync(
        int idUser,
        string kind,
        string title,
        string? body,
        string? linkUrl,
        object? payload,
        CancellationToken ct = default)
    {
        Sent.Add((idUser, kind, title));
        return Task.FromResult<Notification?>(null);
    }

    public Task<Notification?> UpsertUnreadAsync(
        int idUser,
        string kind,
        string peerToken,
        string title,
        string? body,
        string? linkUrl,
        object payload,
        CancellationToken ct = default) => throw new NotSupportedException();

    public Task<IReadOnlyList<Notification>> CreateForGameAsync(
        int idGame,
        bool enabledByDefault,
        IReadOnlyCollection<int> idUsers,
        string kind,
        string title,
        string? body,
        string? linkUrl,
        object? payload,
        CancellationToken ct = default) => throw new NotSupportedException();
}
