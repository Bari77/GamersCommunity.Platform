using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Moderation;

namespace Platform.Consumer.Security;

public static class ConductRule
{
    /// <summary>
    /// Checks the code of a broken rule.
    /// </summary>
    /// <exception cref="BadRequestException"><c>RULE_MANDATORY</c>.</exception>
    public static string Require(string? rule)
    {
        var code = rule?.Trim().ToLowerInvariant() ?? "";
        return ConductRules.All.Contains(code)
            ? code
            : throw new BadRequestException("RULE_MANDATORY", "The broken rule is mandatory");
    }
}
