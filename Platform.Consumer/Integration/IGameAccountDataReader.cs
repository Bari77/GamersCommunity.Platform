using GamersCommunity.Core.AccountData;
using GamersCommunity.Core.Rabbit;
using Newtonsoft.Json.Linq;

namespace Platform.Consumer.Integration;

/// <summary>
/// Asks the games what they hold about a player. Every registered game is asked, withdrawn ones too: their data still exists.
/// </summary>
public interface IGameAccountDataReader
{
    Task<IReadOnlyList<GameAnswer<JToken>>> ExportAsync(CallerIdentity caller, CancellationToken ct = default);

    Task<IReadOnlyList<GameAnswer<List<AccountLeadership>>>> ListLeadershipsAsync(CallerIdentity caller, CancellationToken ct = default);
}
