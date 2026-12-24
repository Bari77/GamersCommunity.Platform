using GamersCommunity.Core.Database;

namespace Platform.Database.Models;

public partial class Report : IKeyTable
{
    public int Id { get; set; }

    public Guid PublicId { get; set; }

    public DateTime CreationDate { get; set; }

    public DateTime ModificationDate { get; set; }

    /// <summary>Null for a visitor without an account.</summary>
    public int? IdReporter { get; set; }

    /// <summary>Null when the report names a page and not a player.</summary>
    public int? IdTarget { get; set; }

    /// <summary>One of <c>ConductRules</c>. Null on the reports sent before the reporter had to choose one.</summary>
    public string? Rule { get; set; }

    /// <summary>What the reporter adds about a quoted content.</summary>
    public string? Details { get; set; }

    /// <summary>Name and address left by a visitor, erased a year after the decision.</summary>
    public string? VisitorName { get; set; }

    public string? VisitorEmail { get; set; }

    /// <summary>When a moderator closed the report. Null while it is open.</summary>
    public DateTime? DecisionDate { get; set; }

    public string Reason { get; set; } = null!;

    public string Status { get; set; } = "open";

    public string? LinkUrl { get; set; }

    public virtual User? IdReporterNavigation { get; set; }

    public virtual User? IdTargetNavigation { get; set; }
}
