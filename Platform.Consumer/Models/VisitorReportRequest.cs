namespace Platform.Consumer.Models;

/// <summary>
/// Report of the public form, open to people without an account.
/// </summary>
public sealed class VisitorReportRequest
{
    /// <summary>
    /// Page holding the content.
    /// </summary>
    public string? LinkUrl { get; set; }

    /// <summary>
    /// One of <c>ConductRules</c>.
    /// </summary>
    public string? Rule { get; set; }

    public string? Reason { get; set; }

    /// <summary>
    /// Ignored for a signed-in player. Optional when the content endangers a minor.
    /// </summary>
    public string? Name { get; set; }

    public string? Email { get; set; }

    public bool GoodFaith { get; set; }
}
