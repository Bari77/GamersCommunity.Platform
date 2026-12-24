using GamersCommunity.Core.Events;
using Microsoft.EntityFrameworkCore;
using Platform.Database.Context;
using Platform.Database.Models;
using Serilog;

namespace Platform.Consumer.Notifications;

/// <summary>
/// Tells an author that a moderator took their content down: what it was, the broken rule and why. The author cannot
/// turn this off, and a game withdrawn since still reaches them.
/// </summary>
public sealed class ContentRemovalNotifier(GamersCommunityDbContext context, INotificationWriter writer, ILogger logger)
{
    // Long enough to tell two contents apart, short enough to survive the cut of a quoted report.
    private const int QuoteLength = 80;

    public async Task<Notification?> NotifyAsync(GameContentRemovedEvent removal, CancellationToken ct = default)
    {
        var urlValue = $"/{removal.Game}";
        var game = await context.Games.AsNoTracking()
            .Where(g => g.UrlValue == urlValue)
            .Select(g => new { g.Title })
            .FirstOrDefaultAsync(ct);
        var author = await context.Users.AsNoTracking()
            .Where(u => u.PublicId == removal.AuthorPlatformUserPublicId && u.DeletedAt == null)
            .Select(u => new { u.Id })
            .FirstOrDefaultAsync(ct);
        if (game is null || author is null)
        {
            logger.Warning("Dropped the removal notice {EventId} of '{Game}': unknown game or author.", removal.EventId, removal.Game);
            return null;
        }

        // The same event can be delivered twice.
        var eventId = removal.EventId.ToString();
        if (await context.Notifications.AsNoTracking().AnyAsync(
            n => n.IdUser == author.Id
                && n.Kind == NotificationKinds.ContentRemoved
                && n.PayloadJson != null
                && n.PayloadJson.Contains(eventId),
            ct))
        {
            return null;
        }

        return await writer.CreateAsync(
            author.Id,
            NotificationKinds.ContentRemoved,
            NotificationMessageIds.ContentRemovedTitle,
            NotificationMessageIds.ContentRemovedBody,
            null,
            new
            {
                eventId = removal.EventId,
                gameTitle = game.Title,
                excerpt = removal.Excerpt,
                rule = removal.Rule,
                explanation = removal.Explanation,
                reported = await WasReportedAsync(author.Id, removal.Excerpt, ct),
            },
            ct);
    }

    /// <summary>
    /// The author is told whether someone reported the content, never who.
    /// </summary>
    private async Task<bool> WasReportedAsync(int idAuthor, string excerpt, CancellationToken ct)
    {
        var quote = excerpt.Length <= QuoteLength ? excerpt : excerpt[..QuoteLength];
        return quote.Length > 0
            && await context.Reports.AsNoTracking().AnyAsync(r => r.IdTarget == idAuthor && r.Reason.Contains(quote), ct);
    }
}
