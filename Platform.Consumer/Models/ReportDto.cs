namespace Platform.Consumer.Models;

public sealed class ReportDto
{
    public Guid PublicId { get; init; }
    public Guid ReporterPublicId { get; init; }
    public string ReporterNickname { get; init; } = "";
    public string ReporterDiscriminator { get; init; } = "";
    public Guid TargetPublicId { get; init; }
    public string TargetNickname { get; init; } = "";
    public string TargetDiscriminator { get; init; } = "";
    public string TargetAvatarUrl { get; init; } = "";
    public string Reason { get; init; } = "";

    public string? Rule { get; init; }

    public string? Details { get; init; }

    /// <summary>
    /// Set when the reporter has no account: the moderator answers by e-mail.
    /// </summary>
    public string? VisitorName { get; init; }

    public string? VisitorEmail { get; init; }

    public DateTime? DecisionDate { get; init; }
    public string Status { get; init; } = "";
    public string? LinkUrl { get; init; }
    public DateTime CreationDate { get; init; }
}
