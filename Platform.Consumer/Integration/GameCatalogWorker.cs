using GamersCommunity.Core.Games;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace Platform.Consumer.Integration;

/// <summary>
/// Publishes the game catalog at startup, whenever a restarted Gateway asks for it, and every few minutes as a safety net.
/// </summary>
public sealed class GameCatalogWorker(IServiceScopeFactory scopeFactory, GameDiscoveryRequests requests, ILogger logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    await scope.ServiceProvider.GetRequiredService<IGameCatalogPublisher>().PublishAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.Error(ex, "Could not read the game catalog.");
                }

                await requests.WaitAsync(Interval, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host is stopping.
        }
    }
}
