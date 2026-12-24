using System.Collections.Concurrent;
using GamersCommunity.Core.AccountData;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Rabbit;
using Microsoft.Extensions.Options;

namespace Platform.Tests.Integration;

/// <summary>
/// A game that holds the data of one player, with the Core code every game runs.
/// </summary>
public sealed class GameStub : IAccountDataProvider, IAsyncDisposable
{
    private readonly CancellationTokenSource _stop = new();
    private readonly ConcurrentQueue<UserDeletedEvent> _deleted = new();
    private readonly Task _listening;
    private readonly GameStubSubscriber _subscriber;

    private GameStub(RabbitMQSettings broker, string id)
    {
        var router = new BusRouter([new AccountDataService(this)]);
        _listening = new GameStubConsumer(Options.Create(broker), router) { QUEUE = $"{id}_queue" }.StartListeningAsync(_stop.Token);
        _subscriber = new GameStubSubscriber(broker, _deleted);
    }

    public static async Task<GameStub> StartAsync(RabbitMQSettings broker, string id)
    {
        var stub = new GameStub(broker, id);
        await stub._subscriber.StartAsync(CancellationToken.None);
        return stub;
    }

    public Task<object?> ExportAsync(Guid accountId, CancellationToken ct = default) =>
        Task.FromResult<object?>(new { Sheet = $"Sheet of {accountId}" });

    public Task<IReadOnlyList<AccountLeadership>> ListLeadershipsAsync(Guid accountId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<AccountLeadership>>(
            [new AccountLeadership { Group = "Watchers", Successor = "Thalia" }, new AccountLeadership { Group = "Alone" }]);

    public Task EraseAsync(Guid accountId, Guid userPublicId, CancellationToken ct = default) => Task.CompletedTask;

    public async Task<bool> WasToldToEraseAsync(Guid accountId, Guid userPublicId)
    {
        for (var attempt = 0; attempt < 75; attempt++)
        {
            if (_deleted.Any(e => e.AccountId == accountId && e.UserPublicId == userPublicId))
                return true;

            await Task.Delay(200);
        }

        return false;
    }

    public async ValueTask DisposeAsync()
    {
        await _stop.CancelAsync();
        await _listening;
        await _subscriber.StopAsync(CancellationToken.None);
        _subscriber.Dispose();
        _stop.Dispose();
    }
}
