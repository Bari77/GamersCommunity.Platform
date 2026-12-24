namespace Platform.Consumer.Integration;

/// <param name="Game">Title of the game.</param>
/// <param name="Available">False when the game did not answer.</param>
/// <param name="Value">Its answer, null when it holds nothing about the player.</param>
/// <typeparam name="T">What was asked for.</typeparam>
public sealed record GameAnswer<T>(string Game, bool Available, T? Value)
    where T : class;
