using GamersCommunity.Core.Events;
using GamersCommunity.Core.Games;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Security;
using Platform.Database.Context;
using Platform.Database.Models;
using Serilog;

namespace Platform.Consumer.Integration;

/// <summary>
/// Stores the games that introduce themselves on the bus.
/// </summary>
public sealed class GameRegistry(GamersCommunityDbContext context, IGameCatalogPublisher catalog, ILogger logger)
{
    /// <summary>
    /// Announcements come every few seconds; the database only needs to know roughly when the last one came.
    /// </summary>
    private static readonly TimeSpan LastSeenPrecision = TimeSpan.FromMinutes(1);

    private static readonly string[] RoleCodes = [GameRoleCodes.Admin, GameRoleCodes.Moderator, GameRoleCodes.Member];

    /// <summary>
    /// Microservice identifier of a stored game: <c>/world-of-warcraft</c> gives <c>worldofwarcraft</c>.
    /// </summary>
    public static string ToMicroserviceId(string urlValue) =>
        urlValue.Trim('/').Replace("-", string.Empty, StringComparison.Ordinal);

    public async Task RegisterAsync(GameManifest manifest, CancellationToken ct)
    {
        var errors = GameManifestValidator.Validate(manifest);
        if (errors.Count > 0)
        {
            logger.Warning("Refused game '{Slug}': {Errors}", manifest.Slug, string.Join(" ", errors));
            return;
        }

        var urlValue = $"/{manifest.Slug}";
        var now = DateTime.UtcNow;
        var json = IntegrationEventSerializer.Serialize(manifest);
        var game = await context.Games.FirstOrDefaultAsync(g => g.UrlValue == urlValue, ct);

        if (game?.Manifest == json)
        {
            if (game.LastSeenAt is null || now - game.LastSeenAt >= LastSeenPrecision)
            {
                game.LastSeenAt = now;
                await context.SaveChangesAsync(ct);
            }

            return;
        }

        if (game is null)
        {
            var taken = await context.Games.AsNoTracking().Select(g => g.UrlValue).ToListAsync(ct);
            if (taken.Any(other => ToMicroserviceId(other) == manifest.Id))
            {
                logger.Warning("Refused game '{Slug}': another game already uses the id '{Id}'.", manifest.Slug, manifest.Id);
                return;
            }

            game = new Game { UrlValue = urlValue, CreationDate = now };
            context.Games.Add(game);
        }

        game.Title = manifest.Title;
        game.Picture = $"{manifest.Front.Url}/{manifest.Front.Logo.TrimStart('/')}";
        game.IdTypeNavigation = await context.GameTypes.FirstOrDefaultAsync(t => t.Entitled == manifest.Genre, ct)
            ?? new GameType { Entitled = manifest.Genre, CreationDate = now, ModificationDate = now };
        game.Manifest = json;
        game.LastSeenAt = now;
        game.ModificationDate = now;

        var existingRoles = await context.GameRoles.Where(r => r.IdGame == game.Id).Select(r => r.Code).ToListAsync(ct);
        context.GameRoles.AddRange(RoleCodes.Except(existingRoles).Select(code => new GameRole { IdGameNavigation = game, Code = code }));

        await context.SaveChangesAsync(ct);
        logger.Information("Registered game '{Slug}'.", manifest.Slug);
        await catalog.PublishAsync(ct);
    }
}
