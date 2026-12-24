using System.Text.Json;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Notifications;
using Platform.Consumer.Security;
using Platform.Consumer.Services;
using Platform.Consumer.Services.Data;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Tests.Services.Data;

/// <summary>
/// A report is acknowledged, then its sender learns the decision, with or without an account.
/// </summary>
public sealed class ReportsServiceTests : IDisposable
{
    private const string Page = "https://site.test/users/7";
    private const string Reason = "He insults my son there";

    private readonly GamersCommunityDbContext _context = new FakeDataset().CreateFakeContext();
    private readonly RecordingNotificationWriter _notifications = new();
    private readonly User _reporter;
    private readonly User _target;
    private readonly User _moderator;

    public ReportsServiceTests()
    {
        var users = _context.Users.OrderBy(u => u.Id).Take(3).ToList();
        (_reporter, _target, _moderator) = (users[0], users[1], users[2]);
        _context.UserSiteRoles.Add(new UserSiteRole { IdUser = _moderator.Id, IdSiteRole = 2 });
        _context.SaveChanges();
    }

    public void Dispose() => _context.Dispose();

    [Fact]
    public async Task Player_is_told_the_report_is_received_then_the_decision_once()
    {
        var report = await SendAsync("Create", _reporter, new { targetPublicId = _target.PublicId, reason = Reason, rule = "harassment", details = " Twice " });
        var id = report.GetProperty("publicId").GetGuid();
        await SendAsync("Update", _moderator, new { status = ReportStatuses.Actioned }, id);
        await SendAsync("Update", _moderator, new { status = ReportStatuses.Actioned }, id);

        Assert.Equal(
            [NotificationMessageIds.ReportReceivedTitle, NotificationMessageIds.ReportActionedTitle],
            _notifications.Sent.Select(n => n.Title));
        Assert.All(_notifications.Sent, n => Assert.Equal((_reporter.Id, NotificationKinds.Report), (n.IdUser, n.Kind)));
        var stored = await _context.Reports.AsNoTracking().SingleAsync(r => r.PublicId == id);
        Assert.Equal(("harassment", "Twice"), (stored.Rule, stored.Details));
        Assert.NotNull(stored.DecisionDate);

        await SendAsync("Update", _moderator, new { status = ReportStatuses.Open }, id);
        Assert.Null((await _context.Reports.AsNoTracking().SingleAsync(r => r.PublicId == id)).DecisionDate);
        Assert.Equal(2, _notifications.Sent.Count);
    }

    [Fact]
    public async Task Unknown_rule_is_refused_and_an_older_game_may_send_none()
    {
        await RefusedAsync("RULE_MANDATORY", "Create", _reporter, new { targetPublicId = _target.PublicId, reason = Reason, rule = "ugly" });
        await SendAsync("Create", _reporter, new { targetPublicId = _target.PublicId, reason = Reason });
    }

    [Fact]
    public async Task Visitor_reports_a_page_and_the_moderator_reads_how_to_answer()
    {
        var form = new { linkUrl = Page, rule = "harassment", reason = Reason, name = "Rosie", email = "rosie@example.test", goodFaith = true };
        var receipt = await SendAsync("Submit", null, form);
        var again = await SendAsync("Submit", null, form);

        Assert.Equal(receipt.GetProperty("publicId").GetGuid(), again.GetProperty("publicId").GetGuid());
        Assert.False(receipt.TryGetProperty("reason", out _));
        var listed = (await SendAsync("List", _moderator, new { status = ReportStatuses.Open })).EnumerateArray()
            .Single(r => r.GetProperty("publicId").GetGuid() == receipt.GetProperty("publicId").GetGuid());
        Assert.Equal("rosie@example.test", listed.GetProperty("visitorEmail").GetString());
        Assert.Equal(Guid.Empty, listed.GetProperty("targetPublicId").GetGuid());

        await SendAsync("Update", _moderator, new { status = ReportStatuses.Dismissed }, receipt.GetProperty("publicId").GetGuid());
        Assert.Empty(_notifications.Sent);
    }

    [Theory]
    [InlineData("LINK_MANDATORY", "", "harassment", Reason, "Rosie", "rosie@example.test", true)]
    [InlineData("RULE_MANDATORY", Page, "", Reason, "Rosie", "rosie@example.test", true)]
    [InlineData("REASON_MANDATORY", Page, "harassment", "bad", "Rosie", "rosie@example.test", true)]
    [InlineData("NAME_MANDATORY", Page, "harassment", Reason, "", "rosie@example.test", true)]
    [InlineData("INVALID_EMAIL", Page, "harassment", Reason, "Rosie", "", true)]
    [InlineData("INVALID_EMAIL", Page, "sexual", Reason, "", "not an address", true)]
    [InlineData("GOOD_FAITH_MANDATORY", Page, "harassment", Reason, "Rosie", "rosie@example.test", false)]
    public async Task Visitor_form_refuses(string code, string linkUrl, string rule, string reason, string name, string email, bool goodFaith) =>
        await RefusedAsync(code, "Submit", null, new { linkUrl, rule, reason, name, email, goodFaith });

    [Fact]
    public async Task Danger_for_a_minor_is_reported_anonymously_and_a_player_by_their_account()
    {
        await SendAsync("Submit", null, new { linkUrl = Page, rule = "sexual", reason = Reason, goodFaith = true });
        await SendAsync("Submit", _reporter, new { linkUrl = Page, rule = "hate", reason = Reason, name = "Ignored", goodFaith = true });

        Assert.Equal([null, _reporter.Id], _context.Reports.Where(r => r.LinkUrl == Page).OrderBy(r => r.Id).Select(r => r.IdReporter));
        Assert.All(_context.Reports.Where(r => r.LinkUrl == Page), r => Assert.Null(r.VisitorName));
        Assert.Equal(_reporter.Id, Assert.Single(_notifications.Sent).IdUser);
    }

    [Fact]
    public async Task Visitor_is_forgotten_a_year_after_the_decision()
    {
        var receipt = await SendAsync(
            "Submit", null, new { linkUrl = Page, rule = "spam", reason = Reason, name = "Rosie", email = "rosie@example.test", goodFaith = true });
        var id = receipt.GetProperty("publicId").GetGuid();
        await DeletedAccountsCleaner.CleanAsync(_context, DateTime.UtcNow.AddMonths(24), CancellationToken.None);
        await SendAsync("Update", _moderator, new { status = ReportStatuses.Dismissed }, id);

        await DeletedAccountsCleaner.CleanAsync(_context, DateTime.UtcNow.AddMonths(11), CancellationToken.None);
        Assert.Equal("Rosie", (await _context.Reports.AsNoTracking().SingleAsync(r => r.PublicId == id)).VisitorName);
        await DeletedAccountsCleaner.CleanAsync(_context, DateTime.UtcNow.AddMonths(13), CancellationToken.None);
        var report = await _context.Reports.AsNoTracking().SingleAsync(r => r.PublicId == id);
        Assert.Equal((null, null, Reason), (report.VisitorName, report.VisitorEmail, report.Reason));
    }

    private async Task<JsonElement> SendAsync(string action, User? caller, object data, Guid? publicId = null)
    {
        var service = new ReportsService(_context, new NoopRealtimeEventPublisher(), _notifications);
        using var document = JsonDocument.Parse(await service.HandleAsync(new BusMessage
        {
            Type = BusServiceTypeEnum.DATA,
            Resource = "Reports",
            Action = action,
            PublicId = publicId,
            Data = JsonSerializer.Serialize(data),
            Caller = caller is null ? null : new CallerIdentity { Subject = caller.IdKeycloak.ToString() },
        }));
        return document.RootElement.Clone();
    }

    private async Task RefusedAsync(string code, string action, User? caller, object data) =>
        Assert.Equal(code, (await Assert.ThrowsAsync<BadRequestException>(() => SendAsync(action, caller, data))).Code);
}
