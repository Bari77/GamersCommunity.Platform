namespace Platform.Consumer.Models;

/// <summary>
/// Acknowledgement shown to the sender of a report.
/// </summary>
public sealed class ReportReceiptDto
{
    public Guid PublicId { get; init; }

    public DateTime CreationDate { get; init; }
}
