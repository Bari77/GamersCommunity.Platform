namespace Platform.Tests.Integration;

/// <summary>
/// A player known to the running consumer.
/// </summary>
public sealed record SignedUpUser(Guid Caller, int Id, Guid PublicId);
