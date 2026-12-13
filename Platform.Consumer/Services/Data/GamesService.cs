using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Integration;
using Platform.Consumer.Models;
using Platform.Consumer.Security;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Consumer.Services.Data;

/// <summary>
/// Catalog of the games that registered themselves (see <see cref="GameRegistry"/>).
/// </summary>
public class GamesService(GamersCommunityDbContext context, IGameCatalogPublisher catalog) : IBusService
{
    BusServiceTypeEnum IBusService.Type => BusServiceTypeEnum.DATA;

    public string Resource => "Games";

    public async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default) =>
        message.Action.ToUpperInvariant() switch
        {
            "LIST" => JsonSafe.Serialize(await ListAsync(ct)),
            "STAFFLIST" => JsonSafe.Serialize(await StaffListAsync(message, ct)),
            "UPDATE" => JsonSafe.Serialize(await UpdateAsync(message, ct)),
            _ => throw new InternalServerErrorException("ACTION_NOT_IMPLEMENTED", $"Action {message.Action} not implemented"),
        };

    private async Task<List<GameDto>> ListAsync(CancellationToken ct)
    {
        var games = await context.Games.AsNoTracking()
            .Where(g => !g.IsDisabled && g.Manifest != null)
            .OrderBy(g => g.Id)
            .ToListAsync(ct);

        return [.. games.Select(g =>
        {
            var manifest = ReadManifest(g)!;
            return new GameDto
            {
                Id = g.Id,
                Title = g.Title,
                UrlValue = g.UrlValue,
                LogoUrl = g.Picture,
                IdType = g.IdType,
                Front = manifest.Front,
                Navigation = manifest.Navigation,
                Search = manifest.Search,
            };
        })];
    }

    private async Task<List<StaffGameDto>> StaffListAsync(BusMessage message, CancellationToken ct)
    {
        await CallerAuth.RequireSiteRoleAsync(context, message, SiteRoleCodes.Admin, ct);
        var games = await context.Games.AsNoTracking().Include(g => g.IdTypeNavigation).OrderBy(g => g.Title).ToListAsync(ct);
        return [.. games.Select(ToStaffDto)];
    }

    private async Task<StaffGameDto> UpdateAsync(BusMessage message, CancellationToken ct)
    {
        await CallerAuth.RequireSiteRoleAsync(context, message, SiteRoleCodes.Admin, ct);
        if (message.Id is not { } id)
            throw new BadRequestException("ID_MANDATORY", "Id mandatory");
        if (string.IsNullOrEmpty(message.Data)
            || ConsumerParamParser.ToObject<UpdateGameRequest>(message.Data).IsDisabled is not { } isDisabled)
        {
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");
        }

        var game = await context.Games.Include(g => g.IdTypeNavigation).FirstOrDefaultAsync(g => g.Id == id, ct)
            ?? throw new NotFoundException("NOT_FOUND", "Cannot find ressource");
        game.IsDisabled = isDisabled;
        game.ModificationDate = DateTime.UtcNow;
        await context.SaveChangesAsync(ct);
        await catalog.PublishAsync(ct);

        return ToStaffDto(game);
    }

    private static GameManifest? ReadManifest(Game game) =>
        game.Manifest is null ? null : IntegrationEventSerializer.Deserialize<GameManifest>(game.Manifest);

    private static StaffGameDto ToStaffDto(Game game) => new()
    {
        Id = game.Id,
        Title = game.Title,
        UrlValue = game.UrlValue,
        LogoUrl = game.Picture,
        FrontUrl = ReadManifest(game)?.Front.Url,
        Genre = game.IdTypeNavigation.Entitled,
        LastSeenAt = game.LastSeenAt,
        IsDisabled = game.IsDisabled,
    };
}
