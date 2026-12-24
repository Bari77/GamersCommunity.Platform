using GamersCommunity.Core.Events;
using GamersCommunity.Core.Rabbit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Platform.Consumer.Notifications;
using Serilog;

namespace Platform.Consumer.Integration;

/// <summary>
/// Delivers the notifications and the removal notices games send (<see cref="IntegrationExchanges.GameNotifications"/>). Durable: what games
/// send while the Platform is down is delivered when it comes back.
/// </summary>
public sealed class GameNotificationsSubscriber(
    IOptions<RabbitMQSettings> opts,
    IServiceScopeFactory scopeFactory,
    ILogger logger) : IntegrationEventSubscriber(opts, logger)
{
    protected override string Exchange => IntegrationExchanges.GameNotifications;

    protected override string Queue => IntegrationQueues.ForMicroservice(IntegrationExchanges.GameNotifications, "platform");

    protected override async Task HandleAsync(string type, string json, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        switch (type)
        {
            case IntegrationEventTypes.GameNotificationRequested
                when IntegrationEventSerializer.Deserialize<GameNotificationRequestedEvent>(json) is { } request:
                await scope.ServiceProvider.GetRequiredService<GameNotificationDispatcher>().DispatchAsync(request, ct);
                break;
            case IntegrationEventTypes.GameContentRemoved
                when IntegrationEventSerializer.Deserialize<GameContentRemovedEvent>(json) is { } removal:
                await scope.ServiceProvider.GetRequiredService<ContentRemovalNotifier>().NotifyAsync(removal, ct);
                break;
        }
    }
}
