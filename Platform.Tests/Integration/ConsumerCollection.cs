namespace Platform.Tests.Integration;

/// <summary>
/// One consumer for every integration test; nothing else builds a host meanwhile.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ConsumerCollection : ICollectionFixture<ConsumerFixture>
{
    public const string Name = "Consumer";
}
