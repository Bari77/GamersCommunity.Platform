using GamersCommunity.Core.Events;
using GamersCommunity.Core.Rabbit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Serilog;

namespace Platform.Consumer.Integration;

/// <summary>
/// Hands every game announcement to the <see cref="GameRegistry"/>.
/// </summary>
public sealed class GameAnnouncementsSubscriber(
    IOptions<RabbitMQSettings> opts,
    IServiceScopeFactory scopeFactory,
    IIntegrationEventPublisher publisher,
    ILogger logger) : IntegrationEventSubscriber(opts, logger)
{
    // One at a time: two announcements of a new game must not both try to create it.
    private readonly SemaphoreSlim _gate = new(1, 1);

    protected override string Exchange => IntegrationExchanges.GameAnnouncements;

    protected override string Queue => IntegrationQueues.ForMicroservice(IntegrationExchanges.GameAnnouncements, "platform");

    protected override bool Transient => true;

    // Running games announce themselves now instead of at their next periodic announcement.
    protected override Task OnSubscribedAsync(CancellationToken ct) => publisher.RequestGameDiscoveryAsync(ct);

    public override void Dispose()
    {
        _gate.Dispose();
        base.Dispose();
    }

    protected override async Task HandleAsync(string type, string json, CancellationToken ct)
    {
        if (type != IntegrationEventTypes.GameAnnounced
            || IntegrationEventSerializer.Deserialize<GameAnnouncedEvent>(json) is not { } announced)
        {
            return;
        }

        await _gate.WaitAsync(ct);
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<GameRegistry>().RegisterAsync(announced.Game, ct);
        }
        finally
        {
            _gate.Release();
        }
    }
}
