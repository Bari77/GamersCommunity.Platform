namespace Platform.Tests.Integration;

/// <summary>
/// A game appears by announcing itself on the broker, and leaves when an administrator withdraws it.
/// </summary>
[Collection(ConsumerCollection.Name)]
public class GameRegistrationTests(ConsumerFixture consumer)
{
    [IntegrationFact]
    public async Task A_running_game_is_listed_until_it_is_withdrawn()
    {
        var id = (await consumer.AnnounceGameAsync()).GetProperty("id").GetInt32();

        await consumer.SendAsync("Games", "Update", new { isDisabled = true }, consumer.Admin, id: id);

        Assert.DoesNotContain(
            (await consumer.SendAsync("Games", "List")).EnumerateArray(),
            g => g.GetProperty("id").GetInt32() == id);
        Assert.Contains(
            (await consumer.SendAsync("Games", "StaffList", caller: consumer.Admin)).EnumerateArray(),
            g => g.GetProperty("id").GetInt32() == id && g.GetProperty("isDisabled").GetBoolean());
    }
}
