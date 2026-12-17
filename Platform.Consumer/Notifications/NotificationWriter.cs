using System.Text.Json;
using GamersCommunity.Core.Realtime;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Realtime;
using Platform.Database.Context;
using Platform.Database.Models;
using ILogger = Serilog.ILogger;

namespace Platform.Consumer.Notifications;

public sealed class NotificationWriter(
    GamersCommunityDbContext context,
    IRealtimeEventPublisher realtimePublisher,
    NotificationPreferenceReader preferences,
    ILogger logger) : INotificationWriter
{
    public async Task<Notification?> CreateAsync(
        int idUser,
        string kind,
        string title,
        string? body,
        string? linkUrl,
        object? payload,
        CancellationToken ct = default)
    {
        if (!await WantsPlatformKindAsync(idUser, kind, ct))
            return null;

        var entity = NewNotification(idUser, null, kind, title, body, linkUrl, payload, DateTime.UtcNow);
        await context.Notifications.AddAsync(entity, ct);
        await context.SaveChangesAsync(ct);
        await PublishCreatedAsync(entity, ct);
        return entity;
    }

    public async Task<IReadOnlyList<Notification>> CreateForGameAsync(
        int idGame,
        bool enabledByDefault,
        IReadOnlyCollection<int> idUsers,
        string kind,
        string title,
        string? body,
        string? linkUrl,
        object? payload,
        CancellationToken ct = default)
    {
        var recipients = await preferences.WhoWantsAsync(idUsers, idGame, kind, enabledByDefault, ct);
        if (recipients.Count == 0)
            return [];

        var now = DateTime.UtcNow;
        var entities = recipients.Select(idUser => NewNotification(idUser, idGame, kind, title, body, linkUrl, payload, now)).ToList();
        await context.Notifications.AddRangeAsync(entities, ct);
        await context.SaveChangesAsync(ct);
        foreach (var entity in entities)
            await PublishCreatedAsync(entity, ct);
        return entities;
    }

    public async Task<Notification?> UpsertUnreadAsync(
        int idUser,
        string kind,
        string peerToken,
        string title,
        string? body,
        string? linkUrl,
        object payload,
        CancellationToken ct = default)
    {
        if (!await WantsPlatformKindAsync(idUser, kind, ct))
            return null;

        var now = DateTime.UtcNow;
        var existing = await context.Notifications
            .Where(n =>
                n.IdUser == idUser
                && !n.IsRead
                && n.Kind == kind
                && n.PayloadJson != null
                && n.PayloadJson.Contains(peerToken))
            .OrderByDescending(n => n.ModificationDate)
            .FirstOrDefaultAsync(ct);

        if (existing is null)
        {
            return await CreateAsync(idUser, kind, title, body, linkUrl, payload, ct);
        }

        existing.Title = title;
        existing.Body = body;
        existing.LinkUrl = linkUrl;
        existing.PayloadJson = JsonSerializer.Serialize(payload);
        existing.ModificationDate = now;
        existing.CreationDate = now;
        await context.SaveChangesAsync(ct);
        await PublishCreatedAsync(existing, ct);
        return existing;
    }

    private static Notification NewNotification(
        int idUser,
        int? idGame,
        string kind,
        string title,
        string? body,
        string? linkUrl,
        object? payload,
        DateTime now) => new()
        {
            PublicId = Guid.NewGuid(),
            IdUser = idUser,
            IdGame = idGame,
            Kind = kind,
            Title = title,
            Body = body,
            LinkUrl = linkUrl,
            IsRead = false,
            PayloadJson = payload is null ? null : JsonSerializer.Serialize(payload),
            CreationDate = now,
            ModificationDate = now,
        };

    private async Task<bool> WantsPlatformKindAsync(int idUser, string kind, CancellationToken ct) =>
        !NotificationKinds.Configurable.Contains(kind)
        || (await preferences.WhoWantsAsync([idUser], null, kind, enabledByDefault: true, ct)).Count == 1;

    private async Task PublishCreatedAsync(Notification entity, CancellationToken ct)
    {
        var user = await context.Users.AsNoTracking()
            .Where(u => u.Id == entity.IdUser)
            .Select(u => new { u.IdKeycloak })
            .FirstOrDefaultAsync(ct);

        if (user is null)
        {
            return;
        }

        try
        {
            await realtimePublisher.PublishAsync(
                new NotificationCreatedRealtimeEvent
                {
                    RecipientKeycloak = user.IdKeycloak.ToString("D"),
                    Notification = NotificationRealtimePayload.FromEntity(entity),
                },
                ct);
        }
        catch (Exception ex)
        {
            logger.Warning(ex, "Failed to publish notification.created for {PublicId}.", entity.PublicId);
        }
    }
}
