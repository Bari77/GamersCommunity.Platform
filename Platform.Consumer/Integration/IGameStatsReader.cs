using GamersCommunity.Core.Stats;

namespace Platform.Consumer.Integration;

/// <summary>
/// Asks a game for its dashboard figures (Core <c>docs/GAME_STATS.md</c>).
/// </summary>
public interface IGameStatsReader
{
    /// <returns>The figures, or null when the game did not answer.</returns>
    Task<IReadOnlyList<GameStat>?> ReadAsync(string queue, CancellationToken ct = default);
}
