using GamersCommunity.Core.Events;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Notifications;
using Microsoft.Extensions.Options;

namespace Platform.Tests.Integration;

/// <summary>
/// A game's notification travels the broker to the bell of the players who did not turn it off.
/// </summary>
[Collection(ConsumerCollection.Name)]
public class GameNotificationsTests(ConsumerFixture consumer)
{
    [IntegrationFact]
    public async Task A_game_notification_reaches_the_players_who_want_it()
    {
        var game = await consumer.AnnounceGameAsync(
        [
            new GameNotificationTypeManifest { Key = "club_invite", Label = new Dictionary<string, string> { ["en"] = "Club invitations" } },
        ]);
        var idGame = game.GetProperty("id").GetInt32();
        var slug = game.GetProperty("urlValue").GetString()!.TrimStart('/');
        var alice = await consumer.SignUpAsync("Alice");
        var bob = await consumer.SignUpAsync("Bob");

        await consumer.SendAsync("NotificationPreferences", "Set", new { idGame, kind = "club_invite", isEnabled = false }, bob.Caller);

        await using var publisher = new RabbitIntegrationEventPublisher(Options.Create(consumer.Broker), Serilog.Core.Logger.None);
        await publisher.PublishAsync(IntegrationExchanges.GameNotifications, new GameNotificationRequestedEvent
        {
            Game = slug,
            Notification = new GameNotification
            {
                Kind = "club_invite",
                Recipients = [alice.PublicId, bob.PublicId],
                Title = new Dictionary<string, string> { ["en"] = "You are invited" },
                Path = "/clubs/7",
            },
        });

        var received = await WaitForAsync(alice.Caller, idGame);
        Assert.Equal("club_invite", received.GetProperty("kind").GetString());
        Assert.Equal($"/{slug}/clubs/7", received.GetProperty("linkUrl").GetString());
        Assert.DoesNotContain(
            (await consumer.SendAsync("Notifications", "List", caller: bob.Caller)).EnumerateArray(),
            n => n.TryGetProperty("idGame", out var id) && id.GetInt32() == idGame);
    }

    private async Task<System.Text.Json.JsonElement> WaitForAsync(Guid caller, int idGame)
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < deadline)
        {
            foreach (var item in (await consumer.SendAsync("Notifications", "List", caller: caller)).EnumerateArray())
            {
                if (item.TryGetProperty("idGame", out var id) && id.GetInt32() == idGame)
                    return item;
            }

            await Task.Delay(200);
        }

        throw new TimeoutException("The game notification never reached the player.");
    }
}
