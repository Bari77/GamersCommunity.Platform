using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Integration;
using Platform.Consumer.Models;
using Platform.Consumer.Security;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Consumer.Services.Data;

/// <summary>
/// The file a player downloads with everything the site and the games hold about them, and what the deletion window
/// shows. Always about the caller. The deletion itself is <see cref="AccountsService"/>'s.
/// </summary>
public class AccountDataService(GamersCommunityDbContext context, IGameAccountDataReader games, IMessageContentCipher cipher, TimeProvider clock)
    : IBusService
{
    BusServiceTypeEnum IBusService.Type => BusServiceTypeEnum.DATA;

    public string Resource => "AccountData";

    public async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        var user = await CallerAuth.RequireUserAsync(context, message, ct);
        return message.Action.ToUpperInvariant() switch
        {
            "GETEXPORT" => JsonSafe.Serialize(await ExportAsync(user, message.Caller!, ct)),
            "GETBAN" => JsonSafe.Serialize((await BanAsync(user, ct))!),
            "GETDELETIONPREVIEW" => JsonSafe.Serialize(await PreviewAsync(user, message.Caller!, ct)),
            _ => throw new InternalServerErrorException("ACTION_NOT_IMPLEMENTED", $"Action {message.Action} not implemented"),
        };
    }

    /// <summary>
    /// The ban in force, or null. Every other service turns a banned player away: this is where they read why.
    /// </summary>
    private async Task<BanDto?> BanAsync(User user, CancellationToken ct)
    {
        var bans = await CallerAuth.ActiveSanctions(context, user.Id, SanctionKinds.Ban).ToListAsync(ct);
        var ban = bans.OrderByDescending(b => b.EndDate ?? DateTime.MaxValue).FirstOrDefault();
        return ban is null
            ? null
            : new BanDto
            {
                Nickname = user.Nickname,
                Discriminator = user.Discriminator,
                Reason = ban.Entitled,
                Rule = ban.Rule,
                BeginDate = ban.BeginDate,
                EndDate = ban.EndDate,
            };
    }

    private async Task<AccountDeletionPreviewDto> PreviewAsync(User user, CallerIdentity caller, CancellationToken ct)
    {
        var hasPassword = await context.Accounts.AnyAsync(a => a.Id == user.IdKeycloak && a.PasswordHash != null, ct);
        var answers = await games.ListLeadershipsAsync(caller, ct);
        return new AccountDeletionPreviewDto
        {
            HasPassword = hasPassword,
            Leaderships = [.. answers.SelectMany(a => (a.Value ?? []).Select(l => new LeadershipDto
            {
                Game = a.Game,
                Group = l.Group,
                Successor = l.Successor,
            }))],
            UnavailableGames = [.. answers.Where(a => !a.Available).Select(a => a.Game)],
        };
    }

    private async Task<object> ExportAsync(User user, CallerIdentity caller, CancellationToken ct)
    {
        var answers = await games.ExportAsync(caller, ct);
        return new
        {
            GeneratedAt = clock.GetUtcNow().UtcDateTime,
            Site = await SiteAsync(user, ct),
            Games = answers.Where(a => a.Value is not null).Select(a => new { a.Game, Data = a.Value }).ToList(),
            UnavailableGames = answers.Where(a => !a.Available).Select(a => a.Game).ToList(),
        };
    }

    private async Task<object> SiteAsync(User user, CancellationToken ct)
    {
        var id = user.Id;
        var messages = await context.Messages.AsNoTracking()
            .Where(m => m.IdSender == id && m.Kind == MessageKind.Text)
            .OrderBy(m => m.CreationDate)
            .Select(m => new { m.IdConversation, m.CreationDate, m.Content })
            .ToListAsync(ct);
        var written = messages.ToLookup(m => m.IdConversation);
        var conversations = await context.Conversations.AsNoTracking()
            .Where(c => c.Members.Any(m => m.IdUser == id) || c.Messages.Any(m => m.IdSender == id))
            .Select(c => new
            {
                c.Id,
                c.Kind,
                c.Title,
                With = c.Members.Where(m => m.IdUser != id && m.IdUserNavigation.DeletedAt == null)
                    .Select(m => m.IdUserNavigation.Nickname + "#" + m.IdUserNavigation.Discriminator).ToList(),
            })
            .ToListAsync(ct);

        return new
        {
            Profile = new
            {
                user.PublicId,
                user.Nickname,
                user.Discriminator,
                user.AvatarUrl,
                Email = user.Mail,
                SignedUpAt = user.CreationDate,
                LastConnectionAt = user.LastConnection,
            },
            Terms = await context.Accounts.AsNoTracking().Where(a => a.Id == user.IdKeycloak)
                .Select(a => new { a.TermsVersion, a.TermsAcceptedAt, a.AgeConfirmedAt }).FirstOrDefaultAsync(ct),
            SignInMethods = await SignInMethodsAsync(user.IdKeycloak, ct),
            OpenSessions = await context.AccountSessions.AsNoTracking()
                .Where(s => s.IdAccount == user.IdKeycloak)
                .Select(s => new { OpenedAt = s.CreationDate, ExpiresAt = s.ExpirationDate }).ToListAsync(ct),
            Roles = (await CallerAuth.LoadSiteRoleCodesAsync(context, id, ct)).Concat(
                await context.UserGameRoles.AsNoTracking().Where(r => r.IdUser == id)
                    .Select(r => r.IdGameRoleNavigation.IdGameNavigation.Title + ": " + r.IdGameRoleNavigation.Code).ToListAsync(ct)).ToList(),
            DaysActive = await context.UserActivityDays.AsNoTracking()
                .Where(a => a.IdUser == id).OrderBy(a => a.Day).Select(a => a.Day).ToListAsync(ct),
            Friends = await context.Friends.AsNoTracking()
                .Where(f => f.IdFriendAsking == id || f.IdFriendReceive == id)
                .Select(f => new
                {
                    Player = f.IdFriendAsking == id
                        ? f.IdFriendReceiveNavigation.Nickname + "#" + f.IdFriendReceiveNavigation.Discriminator
                        : f.IdFriendAskingNavigation.Nickname + "#" + f.IdFriendAskingNavigation.Discriminator,
                    AskedByYou = f.IdFriendAsking == id,
                    Status = f.IdFriendStatusNavigation.Entitled,
                    Since = f.CreationDate,
                }).ToListAsync(ct),
            Conversations = conversations.Select(c => new
            {
                c.Kind,
                c.Title,
                c.With,
                YourMessages = written[c.Id].Select(m => new { SentAt = m.CreationDate, Text = cipher.Decrypt(m.Content) }).ToList(),
            }).ToList(),
            Posts = await context.Posts.AsNoTracking().Where(p => p.IdAuthor == id)
                .Select(p => new { p.CreationDate, p.Body, p.MediaUrl, Status = p.IdStatusNavigation.Entitled }).ToListAsync(ct),
            Events = await context.EventsUsersInterests.AsNoTracking().Where(e => e.IdUser == id)
                .Select(e => new { Event = e.IdEventNavigation.Title, Answer = e.IdStatusNavigation.Entitled, e.CreationDate }).ToListAsync(ct),
            Notifications = await context.Notifications.AsNoTracking().Where(n => n.IdUser == id)
                .Select(n => new { n.CreationDate, n.Kind, n.Title, n.Body, n.IsRead, Details = n.PayloadJson }).ToListAsync(ct),
            NotificationPreferences = await context.NotificationPreferences.AsNoTracking().Where(p => p.IdUser == id)
                .Select(p => new { Game = p.IdGameNavigation != null ? p.IdGameNavigation.Title : null, p.Kind, p.IsEnabled }).ToListAsync(ct),

            // Neither the moderator nor the people who reported the player are named: that data is about them.
            Sanctions = await context.Banneds.AsNoTracking().Where(b => b.IdUserBan == id)
                .Select(b => new { b.Kind, b.Rule, Reason = b.Entitled, b.BeginDate, b.EndDate, b.RevokedAt }).ToListAsync(ct),
            ReportsSent = await context.Reports.AsNoTracking().Where(r => r.IdReporter == id)
                .Select(r => new { r.CreationDate, r.Rule, r.Reason, r.Details, r.Status, r.DecisionDate }).ToListAsync(ct),
        };
    }

    private async Task<List<string>> SignInMethodsAsync(Guid accountId, CancellationToken ct)
    {
        var methods = await context.Set<Microsoft.AspNetCore.Identity.IdentityUserLogin<Guid>>().AsNoTracking()
            .Where(l => l.UserId == accountId).Select(l => l.LoginProvider).ToListAsync(ct);
        if (await context.Accounts.AnyAsync(a => a.Id == accountId && a.PasswordHash != null, ct))
            methods.Insert(0, "Password");
        return methods;
    }
}
