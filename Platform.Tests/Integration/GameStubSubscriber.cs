using System.Collections.Concurrent;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Rabbit;
using Microsoft.Extensions.Options;
using Serilog.Core;

namespace Platform.Tests.Integration;

internal sealed class GameStubSubscriber(RabbitMQSettings broker, ConcurrentQueue<UserDeletedEvent> deleted)
    : IntegrationEventSubscriber(Options.Create(broker), Logger.None)
{
    protected override string Exchange => IntegrationExchanges.PlatformEvents;

    protected override string Queue { get; } = $"test_{Guid.NewGuid():N}";

    protected override bool Transient => true;

    protected override Task HandleAsync(string type, string json, CancellationToken ct)
    {
        if (type == IntegrationEventTypes.UserDeleted)
            deleted.Enqueue(IntegrationEventSerializer.Deserialize<UserDeletedEvent>(json)!);

        return Task.CompletedTask;
    }
}
