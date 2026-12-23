namespace Platform.Consumer.Models;

public sealed class GameModeratorRequest
{
    /// <summary>
    /// Microservice id of the game asking, e.g. <c>chessarena</c>.
    /// </summary>
    public string GameId { get; set; } = "";
}
