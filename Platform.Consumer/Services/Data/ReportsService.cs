using System.Net.Mail;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Moderation;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Realtime;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Models;
using Platform.Consumer.Notifications;
using Platform.Consumer.Realtime;
using Platform.Consumer.Security;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Consumer.Services.Data;

public class ReportsService(
    GamersCommunityDbContext context,
    IRealtimeEventPublisher realtimePublisher,
    INotificationWriter notificationWriter)
    : GenericDataService<GamersCommunityDbContext, Report>(context, "Reports")
{
    private const int MinReasonLength = 8;
    private const int MaxReasonLength = 1000;
    private const int MaxLinkLength = 500;
    private const int MaxNameLength = 100;
    private const int MaxEmailLength = 255;

    public override async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        return message.Action.ToUpperInvariant() switch
        {
            "CREATE" => JsonSafe.Serialize(await CreateMineAsync(message, ct)),
            "SUBMIT" => JsonSafe.Serialize(await SubmitAsync(message, ct)),
            "LIST" => JsonSafe.Serialize(await ListStaffAsync(message, ct)),
            "COUNT" => JsonSafe.Serialize(await CountOpenAsync(message, ct)),
            "UPDATE" => JsonSafe.Serialize(await UpdateStaffAsync(message, ct)),
            _ => await base.HandleAsync(message, ct),
        };
    }

    private async Task<ReportDto> CreateMineAsync(BusMessage message, CancellationToken ct)
    {
        var caller = await CallerAuth.RequireUserAsync(Context, message, ct);
        if (string.IsNullOrEmpty(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        var request = ConsumerParamParser.ToObject<CreateReportRequest>(message.Data);
        var reason = RequireReason(request.Reason);
        var rule = string.IsNullOrWhiteSpace(request.Rule) ? null : ConductRule.Require(request.Rule);
        var details = request.Details?.Trim();
        if (details?.Length > MaxReasonLength)
            throw new BadRequestException("DETAILS_TOO_LONG", $"Details must have at most {MaxReasonLength} characters");

        var target = await Context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.PublicId == request.TargetPublicId && u.DeletedAt == null, ct)
            ?? throw new NotFoundException("NOT_FOUND", "Cannot find ressource");

        StaffGuardrails.EnsureNotSelf(caller.Id, target.Id);

        // Reporting the same thing twice does not fill the queue.
        var open = await Context.Reports.AsNoTracking().FirstOrDefaultAsync(
            r => r.IdReporter == caller.Id
                 && r.IdTarget == target.Id
                 && r.Reason == reason
                 && r.Status == ReportStatuses.Open,
            ct);
        if (open is not null)
            return ToDto(open, new Dictionary<int, User> { [caller.Id] = caller, [target.Id] = target });

        var now = DateTime.UtcNow;
        var entity = new Report
        {
            PublicId = Guid.NewGuid(),
            IdReporter = caller.Id,
            IdTarget = target.Id,
            Rule = rule,
            Reason = reason,
            Details = string.IsNullOrEmpty(details) ? null : details,
            Status = ReportStatuses.Open,
            LinkUrl = string.IsNullOrWhiteSpace(request.LinkUrl) ? null : request.LinkUrl.Trim(),
            CreationDate = now,
            ModificationDate = now,
        };

        await Context.Reports.AddAsync(entity, ct);
        await Context.SaveChangesAsync(ct);
        await PublishQueueUpdatedAsync(ct);
        await NotifyReporterAsync(entity, ct);

        return ToDto(entity, new Dictionary<int, User> { [caller.Id] = caller, [target.Id] = target });
    }

    /// <summary>
    /// Public form, open without an account as the law asks. A signed-in player is followed by their account; a visitor
    /// leaves a name and an address, unless the content endangers a minor.
    /// </summary>
    private async Task<ReportReceiptDto> SubmitAsync(BusMessage message, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        var request = ConsumerParamParser.ToObject<VisitorReportRequest>(message.Data);
        var rule = ConductRule.Require(request.Rule);
        var reason = RequireReason(request.Reason);
        var link = request.LinkUrl?.Trim() ?? "";
        if (link.Length is 0 or > MaxLinkLength)
            throw new BadRequestException("LINK_MANDATORY", $"The address of the page must have 1 to {MaxLinkLength} characters");
        if (!request.GoodFaith)
            throw new BadRequestException("GOOD_FAITH_MANDATORY", "The good faith statement is mandatory");

        var caller = message.Caller?.Subject is null ? null : await CallerAuth.RequireUserAsync(Context, message, ct);
        var (name, email) = caller is null ? RequireVisitor(request, rule) : (null, null);

        var idReporter = caller?.Id;
        var open = await Context.Reports.AsNoTracking().FirstOrDefaultAsync(
            r => r.IdReporter == idReporter
                 && r.VisitorEmail == email
                 && r.LinkUrl == link
                 && r.Reason == reason
                 && r.Status == ReportStatuses.Open,
            ct);
        if (open is not null)
            return new ReportReceiptDto { PublicId = open.PublicId, CreationDate = open.CreationDate };

        var now = DateTime.UtcNow;
        var entity = new Report
        {
            PublicId = Guid.NewGuid(),
            IdReporter = idReporter,
            Rule = rule,
            Reason = reason,
            VisitorName = name,
            VisitorEmail = email,
            Status = ReportStatuses.Open,
            LinkUrl = link,
            CreationDate = now,
            ModificationDate = now,
        };
        await Context.Reports.AddAsync(entity, ct);
        await Context.SaveChangesAsync(ct);
        await PublishQueueUpdatedAsync(ct);
        await NotifyReporterAsync(entity, ct);
        return new ReportReceiptDto { PublicId = entity.PublicId, CreationDate = entity.CreationDate };
    }

    private static (string? Name, string? Email) RequireVisitor(VisitorReportRequest request, string rule)
    {
        var name = request.Name?.Trim() ?? "";
        var email = request.Email?.Trim() ?? "";
        var optional = rule == ConductRules.Sexual;
        if (name.Length > MaxNameLength || (name.Length == 0 && !optional))
            throw new BadRequestException("NAME_MANDATORY", $"Name must have 1 to {MaxNameLength} characters");
        if (email.Length == 0 ? !optional : email.Length > MaxEmailLength || !MailAddress.TryCreate(email, out _))
            throw new BadRequestException("INVALID_EMAIL", "A valid email is mandatory");

        return (name.Length == 0 ? null : name, email.Length == 0 ? null : email);
    }

    private static string RequireReason(string? text)
    {
        var reason = text?.Trim() ?? "";
        return reason.Length is >= MinReasonLength and <= MaxReasonLength
            ? reason
            : throw new BadRequestException(
                "REASON_MANDATORY", $"Reason must be between {MinReasonLength} and {MaxReasonLength} characters");
    }

    /// <summary>
    /// Acknowledges a report, then gives the decision. A visitor is answered by e-mail, by the moderator.
    /// </summary>
    private async Task NotifyReporterAsync(Report report, CancellationToken ct)
    {
        if (report.IdReporter is not { } idReporter)
            return;

        var (title, body) = report.Status switch
        {
            ReportStatuses.Actioned => (NotificationMessageIds.ReportActionedTitle, NotificationMessageIds.ReportActionedBody),
            ReportStatuses.Dismissed => (NotificationMessageIds.ReportDismissedTitle, NotificationMessageIds.ReportDismissedBody),
            _ => (NotificationMessageIds.ReportReceivedTitle, NotificationMessageIds.ReportReceivedBody),
        };
        await notificationWriter.CreateAsync(
            idReporter,
            NotificationKinds.Report,
            title,
            body,
            null,
            new { reportPublicId = report.PublicId, rule = report.Rule, sentAt = report.CreationDate },
            ct);
    }

    private async Task<List<ReportDto>> ListStaffAsync(BusMessage message, CancellationToken ct)
    {
        await CallerAuth.RequireSiteRoleAsync(Context, message, SiteRoleCodes.Moderator, ct);

        var request = string.IsNullOrWhiteSpace(message.Data)
            ? new ReportListRequest()
            : ConsumerParamParser.ToObject<ReportListRequest>(message.Data);

        var take = request.Take is > 0 and <= 50 ? request.Take : 25;
        var query = Context.Reports.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var status = request.Status.Trim().ToLowerInvariant();
            if (status is not (ReportStatuses.Open or ReportStatuses.Actioned or ReportStatuses.Dismissed))
                throw new BadRequestException("INVALID_STATUS", "Report status is invalid");
            query = query.Where(r => r.Status == status);
        }

        if (request.AfterPublicId is { } cursorId && request.AfterCreationDate is { } cursorDate)
        {
            query = query.Where(r =>
                r.CreationDate < cursorDate
                || (r.CreationDate == cursorDate && r.PublicId.CompareTo(cursorId) < 0));
        }

        var rows = await query
            .OrderByDescending(r => r.CreationDate)
            .ThenByDescending(r => r.PublicId)
            .Take(take)
            .ToListAsync(ct);

        var userIds = rows.SelectMany(r => new[] { r.IdReporter, r.IdTarget }).OfType<int>().Distinct().ToList();
        var users = await Context.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, ct);

        return rows.Select(r => ToDto(r, users)).ToList();
    }

    private async Task<ReportOpenCountDto> CountOpenAsync(BusMessage message, CancellationToken ct)
    {
        await CallerAuth.RequireSiteRoleAsync(Context, message, SiteRoleCodes.Moderator, ct);
        return new ReportOpenCountDto { OpenCount = await CountOpenReportsAsync(ct) };
    }

    private async Task<ReportDto> UpdateStaffAsync(BusMessage message, CancellationToken ct)
    {
        await CallerAuth.RequireSiteRoleAsync(Context, message, SiteRoleCodes.Moderator, ct);
        if (string.IsNullOrEmpty(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");
        if (message.PublicId is not Guid publicId)
            throw new BadRequestException("ID_MANDATORY", "Id mandatory");

        var request = ConsumerParamParser.ToObject<UpdateReportRequest>(message.Data);
        var status = request.Status?.Trim().ToLowerInvariant() ?? "";
        if (status is not (ReportStatuses.Open or ReportStatuses.Actioned or ReportStatuses.Dismissed))
            throw new BadRequestException("INVALID_STATUS", "Report status is invalid");

        var entity = await Context.Reports.FirstOrDefaultAsync(r => r.PublicId == publicId, ct)
            ?? throw new NotFoundException("NOT_FOUND", "Cannot find ressource");

        var previousStatus = entity.Status;
        entity.Status = status;
        entity.ModificationDate = DateTime.UtcNow;
        var changed = !string.Equals(previousStatus, status, StringComparison.OrdinalIgnoreCase);
        if (changed)
            entity.DecisionDate = status == ReportStatuses.Open ? null : entity.ModificationDate;
        await Context.SaveChangesAsync(ct);

        if (changed)
        {
            await PublishQueueUpdatedAsync(ct);
            if (status != ReportStatuses.Open)
                await NotifyReporterAsync(entity, ct);
        }

        var users = await Context.Users.AsNoTracking()
            .Where(u => u.Id == entity.IdReporter || u.Id == entity.IdTarget)
            .ToDictionaryAsync(u => u.Id, ct);

        return ToDto(entity, users);
    }

    private async Task PublishQueueUpdatedAsync(CancellationToken ct)
    {
        var recipients = await LoadStaffKeycloakIdsAsync(ct);
        if (recipients.Length == 0)
            return;

        var openCount = await CountOpenReportsAsync(ct);
        await realtimePublisher.PublishAsync(
            new ReportQueueUpdatedRealtimeEvent
            {
                RecipientKeycloaks = recipients,
                OpenCount = openCount,
            },
            ct);
    }

    private async Task<int> CountOpenReportsAsync(CancellationToken ct) =>
        await Context.Reports.AsNoTracking().CountAsync(r => r.Status == ReportStatuses.Open, ct);

    private async Task<string[]> LoadStaffKeycloakIdsAsync(CancellationToken ct) =>
        await Context.UserSiteRoles.AsNoTracking()
            .Where(r =>
                r.IdSiteRoleNavigation.Code == SiteRoleCodes.Admin
                || r.IdSiteRoleNavigation.Code == SiteRoleCodes.Moderator)
            .Select(r => r.IdUserNavigation.IdKeycloak)
            .Distinct()
            .Select(id => id.ToString("D"))
            .ToArrayAsync(ct);

    private static ReportDto ToDto(Report report, IReadOnlyDictionary<int, User> users)
    {
        var reporter = report.IdReporter is { } idReporter ? users.GetValueOrDefault(idReporter) : null;
        var target = report.IdTarget is { } idTarget ? users.GetValueOrDefault(idTarget) : null;
        return new ReportDto
        {
            PublicId = report.PublicId,
            ReporterPublicId = reporter?.PublicId ?? Guid.Empty,
            ReporterNickname = reporter?.Nickname ?? "",
            ReporterDiscriminator = reporter?.Discriminator ?? "",
            TargetPublicId = target?.PublicId ?? Guid.Empty,
            TargetNickname = target?.Nickname ?? "",
            TargetDiscriminator = target?.Discriminator ?? "",
            TargetAvatarUrl = target?.AvatarUrl ?? "",
            Reason = report.Reason,
            Rule = report.Rule,
            Details = report.Details,
            VisitorName = report.VisitorName,
            VisitorEmail = report.VisitorEmail,
            DecisionDate = report.DecisionDate,
            Status = report.Status,
            LinkUrl = report.LinkUrl,
            CreationDate = report.CreationDate,
        };
    }
}
