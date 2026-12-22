using GamersCommunity.Core.Events;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Notifications;
using Microsoft.EntityFrameworkCore;
using Platform.Database.Context;
using Serilog;

namespace Platform.Consumer.Notifications;

/// <summary>
/// Turns a game's <see cref="GameNotificationRequestedEvent"/> into notifications of the platform notification center.
/// </summary>
/// <remarks>
/// The game is trusted for nothing: its kind must be declared in its stored manifest, its link stays under its root,
/// and a withdrawn or unknown game sends nothing.
/// </remarks>
public sealed class GameNotificationDispatcher(
    GamersCommunityDbContext context,
    INotificationWriter writer,
    ILogger logger)
{
    public async Task<int> DispatchAsync(GameNotificationRequestedEvent request, CancellationToken ct)
    {
        var urlValue = $"/{request.Game}";
        var game = await context.Games.AsNoTracking()
            .Where(g => g.UrlValue == urlValue && !g.IsDisabled && g.Manifest != null)
            .Select(g => new { g.Id, g.Title, g.Manifest })
            .FirstOrDefaultAsync(ct);
        if (game is null)
        {
            logger.Warning("Dropped notification of unknown or withdrawn game '{Game}'.", request.Game);
            return 0;
        }

        var manifest = IntegrationEventSerializer.Deserialize<GameManifest>(game.Manifest!) ?? new GameManifest();
        var notification = request.Notification;
        var errors = GameNotificationValidator.Validate(notification, manifest);
        if (errors.Count > 0)
        {
            logger.Warning("Dropped notification '{Kind}' of '{Game}': {Errors}", notification.Kind, request.Game, string.Join(" ", errors));
            return 0;
        }

        var recipients = notification.Recipients.Distinct().ToList();
        var idUsers = await context.Users.AsNoTracking()
            .Where(u => recipients.Contains(u.PublicId))
            .Select(u => u.Id)
            .ToListAsync(ct);

        // The same event can be delivered twice: its first notifications are kept, read or not.
        var eventId = request.EventId.ToString();
        var served = await context.Notifications.AsNoTracking()
            .Where(n => idUsers.Contains(n.IdUser)
                && n.IdGame == game.Id
                && n.Kind == notification.Kind
                && n.PayloadJson != null
                && n.PayloadJson.Contains(eventId))
            .Select(n => n.IdUser)
            .ToListAsync(ct);

        var type = manifest.Notifications.First(n => n.Key == notification.Kind);
        var created = await writer.CreateForGameAsync(
            game.Id,
            type.EnabledByDefault,
            [.. idUsers.Except(served)],
            notification.Kind,
            notification.Title["en"],
            notification.Body?.GetValueOrDefault("en"),
            notification.Path is null ? urlValue : $"{urlValue}{notification.Path}",
            new
            {
                game = request.Game,
                gameTitle = game.Title,
                eventId = request.EventId,
                title = notification.Title,
                body = notification.Body,
            },
            ct);
        return created.Count;
    }
}
