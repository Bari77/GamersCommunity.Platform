namespace Platform.Consumer.Integration;

/// <summary>
/// Tells the Gateway which games are open.
/// </summary>
public interface IGameCatalogPublisher
{
    Task PublishAsync(CancellationToken ct = default);
}
