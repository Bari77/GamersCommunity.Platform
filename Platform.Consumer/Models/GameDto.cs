using GamersCommunity.Core.Games;

namespace Platform.Consumer.Models;

/// <summary>
/// Game open to the public, with what the shell needs to load it.
/// </summary>
public sealed class GameDto
{
    public int Id { get; init; }

    public required string Title { get; init; }

    public required string UrlValue { get; init; }

    public required string LogoUrl { get; init; }

    public int IdType { get; init; }

    public required GameFrontManifest Front { get; init; }

    public IReadOnlyList<GameLinkManifest> Navigation { get; init; } = [];

    public GameLinkManifest? Search { get; init; }
}
