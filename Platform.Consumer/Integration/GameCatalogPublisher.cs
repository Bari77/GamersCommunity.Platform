using GamersCommunity.Core.Events;
using Microsoft.EntityFrameworkCore;
using Platform.Database.Context;
using Serilog;

namespace Platform.Consumer.Integration;

public sealed class GameCatalogPublisher(
    GamersCommunityDbContext context,
    IIntegrationEventPublisher publisher,
    ILogger logger) : IGameCatalogPublisher
{
    public async Task PublishAsync(CancellationToken ct = default)
    {
        var urlValues = await context.Games.AsNoTracking()
            .Where(g => !g.IsDisabled && g.Manifest != null)
            .Select(g => g.UrlValue)
            .ToListAsync(ct);

        try
        {
            await publisher.PublishAsync(
                IntegrationExchanges.GameCatalog,
                new GameCatalogEvent { EnabledGameIds = [.. urlValues.Select(GameRegistry.ToMicroserviceId)] },
                ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The worker publishes the same list again a few seconds later.
            logger.Warning(ex, "Could not publish the game catalog.");
        }
    }
}
