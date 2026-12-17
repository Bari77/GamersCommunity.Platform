using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Models;
using Platform.Consumer.Notifications;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Consumer.Services.Data;

/// <summary>
/// The caller's notification preferences: which sources (the platform, each game) and kinds reach their bell.
/// </summary>
/// <remarks>
/// Game kinds come from each enabled game's stored manifest: the Platform names no game.
/// </remarks>
public class NotificationPreferencesService(GamersCommunityDbContext context) : IBusService
{
    BusServiceTypeEnum IBusService.Type => BusServiceTypeEnum.DATA;

    public string Resource => "NotificationPreferences";

    public async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default) =>
        message.Action.ToUpperInvariant() switch
        {
            "LIST" => JsonSafe.Serialize(await ListAsync(await RequireCallerUserIdAsync(message, ct), ct)),
            "SET" => JsonSafe.Serialize(await SetAsync(message, ct)),
            _ => throw new InternalServerErrorException("ACTION_NOT_IMPLEMENTED", $"Action {message.Action} not implemented"),
        };

    private async Task<List<NotificationSourcePreferencesDto>> ListAsync(int me, CancellationToken ct)
    {
        var choices = await context.NotificationPreferences.AsNoTracking()
            .Where(p => p.IdUser == me)
            .ToListAsync(ct);

        bool Choice(int? idGame, string? kind, bool fallback) =>
            choices.FirstOrDefault(c => c.IdGame == idGame && c.Kind == kind)?.IsEnabled ?? fallback;

        var sources = new List<NotificationSourcePreferencesDto>
        {
            new()
            {
                IsEnabled = Choice(null, null, true),
                Kinds = [.. NotificationKinds.Configurable.Select(kind => new NotificationKindPreferenceDto
                {
                    Key = kind,
                    IsEnabled = Choice(null, kind, true),
                    EnabledByDefault = true,
                })],
            },
        };

        foreach (var (game, manifest) in await GamesWithNotificationsAsync(ct))
        {
            sources.Add(new NotificationSourcePreferencesDto
            {
                IdGame = game.Id,
                UrlValue = game.UrlValue,
                Title = game.Title,
                LogoUrl = game.Picture,
                IsEnabled = Choice(game.Id, null, true),
                Kinds = [.. manifest.Notifications.Select(type => new NotificationKindPreferenceDto
                {
                    Key = type.Key,
                    Label = type.Label,
                    Description = type.Description,
                    IsEnabled = Choice(game.Id, type.Key, type.EnabledByDefault),
                    EnabledByDefault = type.EnabledByDefault,
                })],
            });
        }

        return sources;
    }

    private async Task<List<NotificationSourcePreferencesDto>> SetAsync(BusMessage message, CancellationToken ct)
    {
        var me = await RequireCallerUserIdAsync(message, ct);
        if (string.IsNullOrEmpty(message.Data)
            || ConsumerParamParser.ToObject<SetNotificationPreferenceRequest>(message.Data) is not { IsEnabled: { } isEnabled } request)
        {
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");
        }

        var kind = string.IsNullOrWhiteSpace(request.Kind) ? null : request.Kind.Trim();
        if (request.IdGame is { } idGame)
        {
            var game = (await GamesWithNotificationsAsync(ct)).FirstOrDefault(g => g.Game.Id == idGame);
            if (game.Game is null)
                throw new NotFoundException("NOT_FOUND", "Cannot find ressource");
            if (kind is not null && !game.Manifest.Notifications.Any(n => n.Key == kind))
                throw new BadRequestException("UNKNOWN_KIND", $"Game {idGame} sends no '{kind}' notification");
        }
        else if (kind is not null && !NotificationKinds.Configurable.Contains(kind))
        {
            throw new BadRequestException("UNKNOWN_KIND", $"'{kind}' notifications cannot be turned off");
        }

        var now = DateTime.UtcNow;
        var row = await context.NotificationPreferences
            .FirstOrDefaultAsync(p => p.IdUser == me && p.IdGame == request.IdGame && p.Kind == kind, ct);
        if (row is null)
        {
            row = new NotificationPreference { IdUser = me, IdGame = request.IdGame, Kind = kind, CreationDate = now };
            context.NotificationPreferences.Add(row);
        }

        row.IsEnabled = isEnabled;
        row.ModificationDate = now;
        await context.SaveChangesAsync(ct);
        return await ListAsync(me, ct);
    }

    private async Task<List<(Game Game, GameManifest Manifest)>> GamesWithNotificationsAsync(CancellationToken ct)
    {
        var games = await context.Games.AsNoTracking()
            .Where(g => !g.IsDisabled && g.Manifest != null)
            .OrderBy(g => g.Title)
            .ToListAsync(ct);

        return [.. games
            .Select(g => (Game: g, Manifest: IntegrationEventSerializer.Deserialize<GameManifest>(g.Manifest!) ?? new GameManifest()))
            .Where(g => g.Manifest.Notifications.Count > 0)];
    }

    private async Task<int> RequireCallerUserIdAsync(BusMessage message, CancellationToken ct)
    {
        if (message.Caller?.Subject is not { } subject || !Guid.TryParse(subject, out var idKeycloak))
            throw new UnauthorizedException("UNAUTHORIZED", "Authenticated caller required");

        var user = await context.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.IdKeycloak == idKeycloak, ct);

        return user?.Id ?? throw new UnauthorizedException("UNAUTHORIZED", "Caller user not found");
    }
}
