namespace Platform.Consumer.Models;

public sealed class CreateReportRequest
{
    public Guid TargetPublicId { get; set; }
    /// <summary>
    /// Words of the reporter, or the content quoted by the game that holds it.
    /// </summary>
    public string Reason { get; set; } = "";

    /// <summary>
    /// One of <c>ConductRules</c>. A game built on an older Core sends none.
    /// </summary>
    public string? Rule { get; set; }

    public string? Details { get; set; }
    public string? LinkUrl { get; set; }
}
