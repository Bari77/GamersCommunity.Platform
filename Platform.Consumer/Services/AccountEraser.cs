using GamersCommunity.Core.Events;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Outbox;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Security;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Consumer.Services;

/// <summary>
/// Deletes an account for good. Everything is saved at once, with the event that tells the games to do the same.
/// </summary>
/// <remarks>
/// Private and group messages stay for the people who received them, and sanctions and reports for the staff, all
/// signed by a user without a name. <see cref="DeletedAccountsCleaner"/> removes the latter a year later.
/// </remarks>
public sealed class AccountEraser(GamersCommunityDbContext context, IOutbox outbox, EmailFingerprint fingerprints, TimeProvider clock)
{
    public async Task EraseAsync(Account account, CancellationToken ct)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.IdKeycloak == account.Id, ct);
        if (user is not null)
        {
            await EnsureNotLastAdminAsync(user.Id, ct);
            await StageBannedEmailAsync(account, user.Id, ct);
            await StageRowsAsync(user, ct);
            await StageConversationsAsync(user.Id, ct);

            outbox.Add(IntegrationExchanges.PlatformEvents, new UserDeletedEvent { UserPublicId = user.PublicId, AccountId = account.Id });
            Anonymize(user);
        }

        // Its sessions, Google link and claims go with it. Listed here for providers that do not cascade.
        context.AccountSessions.RemoveRange(await context.AccountSessions.Where(s => s.IdAccount == account.Id).ToListAsync(ct));
        context.Accounts.Remove(account);
        await context.SaveChangesAsync(ct);
    }

    /// <summary>
    /// The site would be left without anyone able to name an administrator.
    /// </summary>
    private async Task EnsureNotLastAdminAsync(int userId, CancellationToken ct)
    {
        var admins = await context.UserSiteRoles.AsNoTracking()
            .Where(r => r.IdSiteRoleNavigation.Code == SiteRoleCodes.Admin)
            .Select(r => r.IdUser)
            .ToListAsync(ct);
        if (admins.Count == 1 && admins[0] == userId)
            throw new BadRequestException("LAST_ADMIN", "Name another administrator first");
    }

    private async Task StageBannedEmailAsync(Account account, int userId, CancellationToken ct)
    {
        var bans = await CallerAuth.ActiveSanctions(context, userId, SanctionKinds.Ban).Select(b => b.EndDate).ToListAsync(ct);
        if (bans.Count == 0 || string.IsNullOrEmpty(account.Email))
            return;

        var fingerprint = fingerprints.Of(account.Email);
        var known = await context.BannedEmails.FirstOrDefaultAsync(b => b.Fingerprint == fingerprint, ct);
        if (known is null)
        {
            known = new BannedEmail { Fingerprint = fingerprint };
            context.BannedEmails.Add(known);
        }

        known.IdUser = userId;
        known.EndDate = bans.Contains(null) ? null : bans.Max();
    }

    private async Task StageRowsAsync(User user, CancellationToken ct)
    {
        var id = user.Id;
        var profile = $"/users/{user.PublicId}";

        context.Posts.RemoveRange(await context.Posts.Where(p => p.IdAuthor == id).ToListAsync(ct));
        context.Friends.RemoveRange(await context.Friends.Where(f => f.IdFriendAsking == id || f.IdFriendReceive == id).ToListAsync(ct));
        context.EventsUsersInterests.RemoveRange(await context.EventsUsersInterests.Where(e => e.IdUser == id).ToListAsync(ct));

        // The friend requests others received from them hold their name.
        context.Notifications.RemoveRange(await context.Notifications.Where(n => n.IdUser == id || n.LinkUrl == profile).ToListAsync(ct));
        context.NotificationPreferences.RemoveRange(await context.NotificationPreferences.Where(p => p.IdUser == id).ToListAsync(ct));
        context.UserActivityDays.RemoveRange(await context.UserActivityDays.Where(a => a.IdUser == id).ToListAsync(ct));
        context.UserSiteRoles.RemoveRange(await context.UserSiteRoles.Where(r => r.IdUser == id).ToListAsync(ct));
        context.UserGameRoles.RemoveRange(await context.UserGameRoles.Where(r => r.IdUser == id).ToListAsync(ct));
        context.UserGroupRoles.RemoveRange(await context.UserGroupRoles.Where(r => r.IdUser == id).ToListAsync(ct));

        // "Frodo#0001 joined the group.": the name is in the text.
        var notices = await context.Messages.Where(m => m.IdSender == id && m.Kind != MessageKind.Text).ToListAsync(ct);
        var noticeIds = notices.Select(m => (Guid?)m.PublicId).ToList();
        foreach (var reply in await context.Messages.Where(m => noticeIds.Contains(m.ParentPublicId)).ToListAsync(ct))
            reply.ParentPublicId = null;

        context.Messages.RemoveRange(notices);
    }

    /// <summary>
    /// A private conversation keeps both members, so that the other one still sees who it was with: nobody, now. It
    /// goes once both deleted their account. A group goes to its oldest member, or away with its last one. Guild
    /// channels follow the guild: its game names the next owner.
    /// </summary>
    private async Task StageConversationsAsync(int userId, CancellationToken ct)
    {
        var conversations = await context.Conversations
            .Include(c => c.Members).ThenInclude(m => m.IdUserNavigation)
            .Where(c => c.IdOwner == userId || c.Members.Any(m => m.IdUser == userId))
            .ToListAsync(ct);

        foreach (var conversation in conversations)
        {
            var others = conversation.Members
                .Where(m => m.IdUser != userId && m.IdUserNavigation.DeletedAt == null)
                .OrderBy(m => m.JoinedAt)
                .ToList();
            var managed = conversation.ManagedKey is not null;

            if (others.Count == 0 && !managed)
            {
                await StageRemovalAsync(conversation, ct);
                continue;
            }

            if (conversation.Kind == ConversationKind.Dm)
                continue;

            context.ConversationMembers.RemoveRange(conversation.Members.Where(m => m.IdUser == userId).ToList());
            if (conversation.IdOwner != userId)
                continue;

            var next = managed ? null : others[0];
            conversation.IdOwner = next?.IdUser;
            if (next is not null)
                next.IsOwner = true;
        }
    }

    private async Task StageRemovalAsync(Conversation conversation, CancellationToken ct)
    {
        // Replies point at each other without a cascade, which SQL Server refuses to delete in one go otherwise.
        var messages = await context.Messages.Where(m => m.IdConversation == conversation.Id).ToListAsync(ct);
        foreach (var message in messages)
            message.ParentPublicId = null;

        context.Messages.RemoveRange(messages);
        context.Conversations.Remove(conversation);
    }

    private void Anonymize(User user)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        user.Nickname = "";
        user.Discriminator = "";
        user.AvatarUrl = "";
        user.Mail = null;
        user.LastConnection = null;
        user.IdKeycloak = Guid.NewGuid();
        user.DeletedAt = now;
        user.ModificationDate = now;
    }
}
