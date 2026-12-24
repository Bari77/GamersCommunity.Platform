namespace Platform.Consumer.Models;

public sealed class CreateSanctionRequest
{
    public Guid TargetPublicId { get; set; }
    public string Kind { get; set; } = "";
    public string Entitled { get; set; } = "";

    /// <summary>One of <c>ConductRules</c>.</summary>
    public string? Rule { get; set; }
    public DateTime? EndDate { get; set; }
}
