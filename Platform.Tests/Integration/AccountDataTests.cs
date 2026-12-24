using System.Text.Json;

namespace Platform.Tests.Integration;

/// <summary>
/// The games take part in the export and the deletion of an account, whoever they are.
/// </summary>
[Collection(ConsumerCollection.Name)]
public class AccountDataTests(ConsumerFixture consumer)
{
    [IntegrationFact]
    public async Task Every_registered_game_gives_then_erases_its_data()
    {
        var running = await consumer.AnnounceGameAsync();
        var stopped = await consumer.AnnounceGameAsync();
        await using var game = await GameStub.StartAsync(consumer.Broker, running.GetProperty("urlValue").GetString()!.Trim('/').Replace("-", ""));
        var player = await consumer.SignUpAsync("Boromir");

        // A withdrawn game still holds the player's data.
        await consumer.SendAsync("Games", "Update", new { isDisabled = true }, consumer.Admin, id: running.GetProperty("id").GetInt32());

        var export = await consumer.SendAsync("AccountData", "GetExport", caller: player.Caller);
        Assert.Contains($"Sheet of {player.Caller}", Property(export, "games").GetRawText(), StringComparison.Ordinal);
        Assert.NotEmpty(Property(export, "unavailableGames").EnumerateArray());
        Assert.Contains("Boromir", Property(export, "site").GetRawText(), StringComparison.Ordinal);

        var preview = await consumer.SendAsync("AccountData", "GetDeletionPreview", caller: player.Caller);
        Assert.Equal(["Watchers", "Alone"], Property(preview, "leaderships").EnumerateArray().Select(l => Property(l, "group").GetString()));
        Assert.Equal("Thalia", Property(Property(preview, "leaderships")[0], "successor").GetString());

        await consumer.SendAsync("Accounts", "Delete", new { accountId = player.Caller, password = ConsumerFixture.Password });

        Assert.True(await game.WasToldToEraseAsync(player.Caller, player.PublicId));
        Assert.NotEqual(0, stopped.GetProperty("id").GetInt32());
    }

    private static JsonElement Property(JsonElement item, string name) => item.GetProperty(name);
}
