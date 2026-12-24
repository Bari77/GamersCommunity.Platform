using System.Text.Json;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Moderation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Platform.Database.Context;

namespace Platform.Tests.Integration;

/// <summary>
/// Walks through the screens as players and staff would, so every query and write runs on SQL Server.
/// </summary>
[Collection(ConsumerCollection.Name)]
public class CommunityTests(ConsumerFixture consumer)
{
    private const int Accepted = 2;

    [IntegrationFact]
    public async Task Profile_is_searchable_and_editable()
    {
        var user = await consumer.SignUpAsync("Galadriel");

        Assert.Contains(user.PublicId, Ids(await consumer.SendAsync("Users", "Search", new { query = "aladr" })));
        Assert.Contains(user.PublicId, Ids(await consumer.SendAsync("Users", "Search", new { query = "Galad#" })));
        await consumer.SendAsync("Users", "Update", new { nickname = "Celeborn" }, user.Caller, user.PublicId);
        var profile = await consumer.SendAsync("Users", "Get", publicId: user.PublicId);
        Assert.Equal("Celeborn", profile.GetProperty("nickname").GetString());
        Assert.Equal(user.Id, (await consumer.SendAsync("Users", "Touch", caller: user.Caller)).GetProperty("id").GetInt32());
    }

    [IntegrationFact]
    public async Task Friends_talk_in_private_and_in_groups()
    {
        var frodo = await consumer.SignUpAsync("Frodo");
        var sam = await consumer.SignUpAsync("Samwise");
        var pippin = await consumer.SignUpAsync("Pippin");
        await BefriendAsync(frodo, sam);
        await BefriendAsync(frodo, pippin);
        var friends = await consumer.SendAsync("Friends", "ARE_FRIENDS", new { firstUserPublicId = frodo.PublicId, secondUserPublicId = sam.PublicId });
        Assert.True(friends.GetProperty("areFriends").GetBoolean());
        Assert.Equal(2, (await consumer.SendAsync("Friends", "List", caller: frodo.Caller)).GetArrayLength());

        var dm = Id(await consumer.SendAsync("Conversations", "Create", new { memberIds = new[] { sam.Id } }, frodo.Caller));
        var first = await SayAsync(dm, frodo, "Sméagol 🧙");
        var reply = await SayAsync(dm, sam, "Précieux", first);
        var inbox = Assert.Single((await consumer.SendAsync("Conversations", "List", caller: sam.Caller)).EnumerateArray());
        Assert.Equal("Précieux", inbox.GetProperty("lastMessage").GetString());
        var thread = await consumer.SendAsync("Messages", "ListThread", new { conversationPublicId = dm, beforePublicId = reply, take = 5 }, sam.Caller);
        Assert.Equal("Sméagol 🧙", Assert.Single(thread.EnumerateArray()).GetProperty("content").GetString());
        await consumer.SendAsync("Messages", "MarkRead", new { conversationPublicId = dm }, sam.Caller);
        await consumer.SendAsync("Messages", "Get", caller: sam.Caller, publicId: first);

        await using (var scope = consumer.Services.CreateAsyncScope())
        {
            var stored = await scope.ServiceProvider.GetRequiredService<GamersCommunityDbContext>().Messages.AsNoTracking()
                .SingleAsync(m => m.PublicId == first);
            Assert.StartsWith("gc1.", stored.Content);
        }

        var group = Id(await consumer.SendAsync("Conversations", "Create", new { memberIds = new[] { sam.Id, pippin.Id }, title = "Shire" }, frodo.Caller));
        await consumer.SendAsync("Conversations", "Update", new { title = "The Shire" }, frodo.Caller, group);
        await consumer.SendAsync("Conversations", "RemoveMembers", new { memberIds = new[] { pippin.Id } }, frodo.Caller, group);
        await consumer.SendAsync("Conversations", "AddMembers", new { memberIds = new[] { pippin.Id } }, frodo.Caller, group);
        var sheet = await consumer.SendAsync("Conversations", "Get", caller: pippin.Caller, publicId: group);
        Assert.Equal("The Shire", sheet.GetProperty("title").GetString());
        Assert.Equal(3, sheet.GetProperty("members").GetArrayLength());
        await consumer.SendAsync("Conversations", "Delete", caller: frodo.Caller, publicId: group);
        Assert.Empty((await consumer.SendAsync("Conversations", "List", caller: pippin.Caller)).EnumerateArray());
    }

    /// <summary>
    /// Everything a player can leave behind, so that every foreign key of the site is met on SQL Server.
    /// </summary>
    [IntegrationFact]
    public async Task Deleted_player_leaves_their_messages_only()
    {
        var frodo = await consumer.SignUpAsync("Frodeleted");
        var sam = await consumer.SignUpAsync("Samwise");
        var pippin = await consumer.SignUpAsync("Pippin");
        await BefriendAsync(frodo, sam);
        await BefriendAsync(frodo, pippin);
        var dm = Id(await consumer.SendAsync("Conversations", "Create", new { memberIds = new[] { sam.Id } }, frodo.Caller));
        var first = await SayAsync(dm, frodo, "Au revoir");
        await SayAsync(dm, sam, "Adieu", first);
        var group = Id(await consumer.SendAsync("Conversations", "Create", new { memberIds = new[] { sam.Id, pippin.Id } }, frodo.Caller));
        var idEvent = (await consumer.SendAsync("Events", "List"))[0].GetProperty("id").GetInt32();
        await using (var scope = consumer.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<GamersCommunityDbContext>();
            var status = await context.EventsUsersStatuses.Select(s => s.Id).FirstAsync();
            context.EventsUsersInterests.Add(new() { IdEvent = idEvent, IdUser = frodo.Id, IdStatus = status });
            context.Banneds.Add(new() { PublicId = Guid.NewGuid(), Entitled = "Spam", BeginDate = DateTime.UtcNow, IdUserBan = frodo.Id, IdModo = frodo.Id, EndDate = DateTime.UtcNow.AddHours(1) });
            context.Reports.Add(new() { PublicId = Guid.NewGuid(), IdReporter = sam.Id, IdTarget = frodo.Id, Reason = "Spam" });
            await context.SaveChangesAsync();
        }

        var export = await consumer.SendAsync("AccountData", "GetExport", caller: frodo.Caller);
        Assert.Contains("Au revoir", export.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("Adieu", export.GetRawText(), StringComparison.Ordinal);
        var preview = await consumer.SendAsync("AccountData", "GetDeletionPreview", caller: frodo.Caller);
        Assert.True(preview.GetProperty("hasPassword").GetBoolean());

        await consumer.SendAsync("Accounts", "Delete", new { accountId = frodo.Caller, password = ConsumerFixture.Password });

        await Assert.ThrowsAnyAsync<AppException>(() => consumer.SendAsync("Users", "Load", new { nickname = "Frodeleted" }, frodo.Caller));
        await Assert.ThrowsAnyAsync<AppException>(() => consumer.SendAsync("Users", "Get", publicId: frodo.PublicId));
        Assert.Empty(Ids(await consumer.SendAsync("Users", "Search", new { query = "Frodeleted" })));
        Assert.Empty((await consumer.SendAsync("Friends", "List", caller: sam.Caller)).EnumerateArray());
        var thread = await consumer.SendAsync("Messages", "ListThread", new { conversationPublicId = dm }, sam.Caller);
        Assert.Equal(2, thread.GetArrayLength());
        Assert.DoesNotContain("Frodeleted", thread.GetRawText(), StringComparison.Ordinal);
        await Assert.ThrowsAnyAsync<AppException>(() => SayAsync(dm, sam, "Encore là ?"));
        var sheet = await consumer.SendAsync("Conversations", "Get", caller: pippin.Caller, publicId: group);
        Assert.DoesNotContain("Frodeleted", sheet.GetRawText(), StringComparison.Ordinal);
        Assert.Equal(2, sheet.GetProperty("members").GetArrayLength());

        await using (var scope = consumer.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<GamersCommunityDbContext>();
            Assert.Equal(1, await context.Banneds.CountAsync(b => b.IdUserBan == frodo.Id));
            Assert.Equal(1, await context.BannedEmails.CountAsync(b => b.IdUser == frodo.Id));
        }

        await consumer.SendAsync("Accounts", "Delete", new { accountId = sam.Caller, password = ConsumerFixture.Password });
        await using (var scope = consumer.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<GamersCommunityDbContext>();
            Assert.False(await context.Conversations.AnyAsync(c => c.PublicId == dm));
        }
    }

    [IntegrationFact]
    public async Task Games_manage_their_roster_channel()
    {
        var leader = await consumer.SignUpAsync("Leader");
        var member = await consumer.SignUpAsync("Member");
        var managedKey = $"lol:team:{Guid.NewGuid():D}";

        await consumer.SendAsync("Conversations", "ENSURE_GUILD", new { managedKey, title = "Fellowship#0001", ownerUserPublicId = leader.PublicId });
        await consumer.SendAsync("Conversations", "ADD_GUILD_MEMBER", new { managedKey, userPublicId = member.PublicId });
        Assert.Single((await consumer.SendAsync("Conversations", "List", caller: member.Caller)).EnumerateArray());
        await consumer.SendAsync("Conversations", "REMOVE_GUILD_MEMBER", new { managedKey, userPublicId = member.PublicId });
        await consumer.SendAsync("Conversations", "DELETE_GUILD", new { managedKey });
        Assert.Empty((await consumer.SendAsync("Conversations", "List", caller: leader.Caller)).EnumerateArray());
    }

    [IntegrationFact]
    public async Task Event_answer_is_kept_once_per_player()
    {
        var user = await consumer.SignUpAsync("Merry");
        var idEvent = (await consumer.SendAsync("Events", "List"))[0].GetProperty("id").GetInt32();

        await consumer.SendAsync("EventsUsersInterests", "Create", new { idEvent, idStatus = 1 }, user.Caller);
        await consumer.SendAsync("EventsUsersInterests", "Create", new { idEvent, idStatus = 2 }, user.Caller);

        var answer = Assert.Single((await consumer.SendAsync("EventsUsersInterests", "List", caller: user.Caller)).EnumerateArray());
        Assert.Equal(2, answer.GetProperty("idStatus").GetInt32());
    }

    [IntegrationFact]
    public async Task Only_the_author_writes_a_post()
    {
        var author = await consumer.SignUpAsync("Bilbo");
        var thief = await consumer.SignUpAsync("Gollum");
        var id = (await consumer.SendAsync("Posts", "Create", new { body = "There and back again", idStatus = 2 }, author.Caller)).GetInt32();
        var post = Id(await consumer.SendAsync("Posts", "Get", id: id));

        await AssertRefusedAsync("FORBIDDEN", () => consumer.SendAsync("Posts", "Delete", caller: thief.Caller, publicId: post));
        await consumer.SendAsync("Posts", "Update", new { body = "The Hobbit", idStatus = 2 }, author.Caller, post);
        Assert.Equal("The Hobbit", (await consumer.SendAsync("Posts", "Get", publicId: post)).GetProperty("body").GetString());
        await consumer.SendAsync("Posts", "Delete", caller: author.Caller, publicId: post);
    }

    [IntegrationFact]
    public async Task Staff_handle_reports_roles_and_sanctions()
    {
        var troll = await consumer.SignUpAsync("Grishnakh");
        var victim = await consumer.SignUpAsync("Boromir");
        await AssertRefusedAsync("FORBIDDEN", () => consumer.SendAsync("Users", "StaffList", caller: victim.Caller));

        // A player reports, a freshly promoted moderator mutes.
        var report = Id(await consumer.SendAsync("Reports", "Create", new { targetPublicId = troll.PublicId, rule = ConductRules.Harassment, reason = "Insults in the chat" }, victim.Caller));
        await consumer.SendAsync("UserSiteRoles", "Update", new { targetPublicId = victim.PublicId, code = "moderator" }, consumer.Admin);
        Assert.True((await consumer.SendAsync("Reports", "Count", caller: victim.Caller)).GetProperty("openCount").GetInt32() > 0);
        var reports = await consumer.SendAsync("Reports", "List", new { status = "open", afterPublicId = Guid.NewGuid(), afterCreationDate = DateTime.UtcNow.AddMinutes(1) }, victim.Caller);
        Assert.Contains(report, Ids(reports));
        await consumer.SendAsync("Reports", "Update", new { status = "actioned" }, victim.Caller, report);
        var told = (await consumer.SendAsync("Notifications", "List", caller: victim.Caller)).EnumerateArray();
        Assert.Contains(told, item => item.GetProperty("title").GetString() == "notifications.report.actioned.title");
        var mute = Id(await consumer.SendAsync("Banned", "Create", new { targetPublicId = troll.PublicId, kind = "mute", rule = ConductRules.Harassment, entitled = "Insults", endDate = DateTime.UtcNow.AddHours(1) }, victim.Caller));

        // The games read the sanction, the player is notified, the staff find them.
        var sanctions = await consumer.SendAsync("Users", "Sanctions", caller: troll.Caller);
        Assert.Equal("Insults", sanctions.GetProperty("activeMute").GetProperty("reason").GetString());
        var notification = Assert.Single((await consumer.SendAsync("Notifications", "List", caller: troll.Caller)).EnumerateArray());
        await consumer.SendAsync("Notifications", "Update", new { }, troll.Caller, Id(notification));
        Assert.Equal(0, (await consumer.SendAsync("Notifications", "MarkAllRead", caller: troll.Caller)).GetInt32());
        foreach (var (sanction, expected) in new[] { ("muted", true), ("banned", false), ("none", false) })
        {
            var muted = await consumer.SendAsync("Users", "StaffList", new
            {
                query = "Grish#",
                sanction,
                lastConnectionAfter = DateTime.UtcNow.AddDays(-1),
                afterPublicId = Guid.NewGuid(),
                afterLastConnection = DateTime.UtcNow.AddMinutes(1),
            }, victim.Caller);
            Assert.Equal(expected, Ids(muted).Contains(troll.PublicId));
        }

        var game = (await consumer.AnnounceGameAsync()).GetProperty("urlValue").GetString();
        await consumer.SendAsync("UserGameRoles", "Update", new { targetPublicId = troll.PublicId, gameUrlValue = game, code = "member" }, consumer.Admin);
        var detail = await consumer.SendAsync("Users", "StaffGet", caller: victim.Caller, publicId: troll.PublicId);
        Assert.Equal("member", Assert.Single(detail.GetProperty("gameRoles").EnumerateArray()).GetProperty("code").GetString());
        Assert.Equal([mute], Ids(await consumer.SendAsync("Banned", "List", caller: victim.Caller, publicId: troll.PublicId)));

        // Only an admin bans, and a ban closes the door.
        var ban = new { targetPublicId = troll.PublicId, kind = "ban", rule = ConductRules.Spam, entitled = "Again" };
        await AssertRefusedAsync("FORBIDDEN", () => consumer.SendAsync("Banned", "Create", ban, victim.Caller));
        var banned = Id(await consumer.SendAsync("Banned", "Create", ban, consumer.Admin));
        await AssertRefusedAsync("BANNED", () => consumer.SendAsync("Users", "Touch", caller: troll.Caller));
        var read = await consumer.SendAsync("AccountData", "GetBan", caller: troll.Caller);
        Assert.Equal(("Again", ConductRules.Spam), (read.GetProperty("reason").GetString(), read.GetProperty("rule").GetString()));
        await consumer.SendAsync("Banned", "Update", new { revoke = true }, consumer.Admin, banned);
        await consumer.SendAsync("Users", "Touch", caller: troll.Caller);
    }

    [IntegrationFact]
    public async Task Visitor_reports_a_content_without_an_account()
    {
        var form = new
        {
            linkUrl = "https://gc.example.test/en-US/home",
            rule = ConductRules.Privacy,
            reason = "Shows my phone number",
            name = "Bilbo",
            email = "bilbo@example.test",
            goodFaith = true,
        };
        var receipt = Id(await consumer.SendAsync("Reports", "Submit", form));
        Assert.Equal(receipt, Id(await consumer.SendAsync("Reports", "Submit", form)));

        var open = await consumer.SendAsync("Reports", "List", new { status = "open" }, consumer.Admin);
        var report = Assert.Single(open.EnumerateArray(), item => Id(item) == receipt);
        Assert.Equal("bilbo@example.test", report.GetProperty("visitorEmail").GetString());
        await consumer.SendAsync("Reports", "Update", new { status = "actioned" }, consumer.Admin, receipt);
    }

    [IntegrationFact]
    public async Task Failed_write_does_not_break_the_next_ones()
    {
        var user = await consumer.SignUpAsync("Saruman");
        await Assert.ThrowsAsync<RpcException>(() => consumer.SendAsync("Posts", "Create", new { body = "Hello", idStatus = 1, mediaKind = new string('x', 5000) }, user.Caller));

        await consumer.SendAsync("Users", "Touch", caller: user.Caller);
    }

    private static async Task AssertRefusedAsync(string code, Func<Task> act) =>
        Assert.Equal(code, (await Assert.ThrowsAsync<RpcException>(act)).Code);

    private async Task BefriendAsync(SignedUpUser asking, SignedUpUser receiving)
    {
        await consumer.SendAsync("Friends", "Create", new { idFriendReceive = receiving.Id }, asking.Caller);
        var request = Assert.Single((await consumer.SendAsync("Friends", "List", caller: receiving.Caller)).EnumerateArray());
        await consumer.SendAsync("Friends", "Update", new { idFriendStatus = Accepted }, receiving.Caller, Id(request));
    }

    private async Task<Guid> SayAsync(Guid conversation, SignedUpUser from, string content, Guid? parent = null) =>
        (await consumer.SendAsync("Messages", "Create", new { conversationPublicId = conversation, content, parentPublicId = parent }, from.Caller)).GetGuid();

    private static Guid Id(JsonElement item) => item.GetProperty("publicId").GetGuid();

    private static Guid[] Ids(JsonElement items) => [.. items.EnumerateArray().Select(Id)];
}
