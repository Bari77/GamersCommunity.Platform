using Microsoft.EntityFrameworkCore;
using Platform.Database.Context;

namespace Platform.Consumer.Notifications;

/// <summary>
/// Tells which users want a kind of notification, from their <see cref="Platform.Database.Models.NotificationPreference"/> rows.
/// </summary>
public sealed class NotificationPreferenceReader(GamersCommunityDbContext context)
{
    /// <summary>
    /// Keeps the users who did not turn off <paramref name="kind"/> nor its whole source.
    /// </summary>
    /// <param name="idUsers">Users to filter.</param>
    /// <param name="idGame">Game that sends the notification, or null for the platform.</param>
    /// <param name="kind">Kind of the notification.</param>
    /// <param name="enabledByDefault">Answer for a user who never chose.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<IReadOnlyList<int>> WhoWantsAsync(
        IReadOnlyCollection<int> idUsers,
        int? idGame,
        string kind,
        bool enabledByDefault,
        CancellationToken ct = default)
    {
        if (idUsers.Count == 0)
            return [];

        var rows = await context.NotificationPreferences.AsNoTracking()
            .Where(p => idUsers.Contains(p.IdUser) && p.IdGame == idGame && (p.Kind == null || p.Kind == kind))
            .Select(p => new { p.IdUser, p.Kind, p.IsEnabled })
            .ToListAsync(ct);

        var byUser = rows.ToLookup(r => r.IdUser);
        return [.. idUsers.Where(idUser =>
        {
            var choices = byUser[idUser].ToList();
            if (choices.Any(c => c.Kind is null && !c.IsEnabled))
                return false;
            return choices.FirstOrDefault(c => c.Kind is not null)?.IsEnabled ?? enabledByDefault;
        })];
    }
}
