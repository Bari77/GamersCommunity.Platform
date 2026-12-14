using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Stats;
using Serilog;

namespace Platform.Consumer.Integration;

/// <summary>
/// Reads a game's figures over RPC. The client fails fast when nothing consumes the queue, so a stopped game
/// costs nothing; a game that hangs costs the RabbitMQ timeout.
/// </summary>
public sealed class GameStatsReader(IRabbitRpcClient rpc, ILogger logger) : IGameStatsReader
{
    public async Task<IReadOnlyList<GameStat>?> ReadAsync(string queue, CancellationToken ct = default)
    {
        try
        {
            var response = await rpc.CallAsync(queue, JsonSafe.Serialize(GameStatsBus.CreateRequest()), ct);
            return JsonSafe.Deserialize<List<GameStat>>(response) ?? [];
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.Warning(ex, "Could not read the figures of {Queue}.", queue);
            return null;
        }
    }
}
