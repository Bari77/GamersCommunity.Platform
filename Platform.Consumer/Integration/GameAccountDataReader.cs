using GamersCommunity.Core.AccountData;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Games;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using Platform.Database.Context;
using Serilog;

namespace Platform.Consumer.Integration;

public sealed class GameAccountDataReader(GamersCommunityDbContext context, IRabbitRpcClient rpc, ILogger logger) : IGameAccountDataReader
{
    /// <summary>
    /// Shorter than the timeout of the Gateway, so that a game that hangs is left out instead of failing the whole answer.
    /// </summary>
    private static readonly TimeSpan GameTimeout = TimeSpan.FromSeconds(10);

    public Task<IReadOnlyList<GameAnswer<JToken>>> ExportAsync(CallerIdentity caller, CancellationToken ct = default) =>
        AskAsync(AccountDataBus.CreateExportRequest(caller), json => Token(json), ct);

    public Task<IReadOnlyList<GameAnswer<List<AccountLeadership>>>> ListLeadershipsAsync(CallerIdentity caller, CancellationToken ct = default) =>
        AskAsync(AccountDataBus.CreateLeadershipsRequest(caller), JsonSafe.Deserialize<List<AccountLeadership>>, ct);

    private static JToken? Token(string json) => JToken.Parse(json) is { Type: not JTokenType.Null } token ? token : null;

    private async Task<IReadOnlyList<GameAnswer<T>>> AskAsync<T>(BusMessage request, Func<string, T?> read, CancellationToken ct)
        where T : class
    {
        var games = await context.Games.AsNoTracking()
            .Where(g => g.Manifest != null)
            .OrderBy(g => g.Title)
            .Select(g => new { g.Title, g.Manifest })
            .ToListAsync(ct);
        var payload = JsonSafe.Serialize(request);

        return await Task.WhenAll(games.Select(async game =>
        {
            try
            {
                var queue = IntegrationEventSerializer.Deserialize<GameManifest>(game.Manifest!)!.Queue;
                return new GameAnswer<T>(game.Title, true, read(await rpc.CallAsync(queue, payload, ct).WaitAsync(GameTimeout, ct)));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.Warning(ex, "'{Game}' did not answer {Action} of the account data.", game.Title, request.Action);
                return new GameAnswer<T>(game.Title, false, null);
            }
        }));
    }
}
