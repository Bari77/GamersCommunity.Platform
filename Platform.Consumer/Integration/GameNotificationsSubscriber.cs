using GamersCommunity.Core.Events;
using GamersCommunity.Core.Rabbit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Platform.Consumer.Notifications;
using Serilog;

namespace Platform.Consumer.Integration;

/// <summary>
/// Delivers the notifications games send (<see cref="IntegrationExchanges.GameNotifications"/>). Durable: what games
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
        if (type != IntegrationEventTypes.GameNotificationRequested
            || IntegrationEventSerializer.Deserialize<GameNotificationRequestedEvent>(json) is not { } request)
        {
            return;
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<GameNotificationDispatcher>().DispatchAsync(request, ct);
    }
}
