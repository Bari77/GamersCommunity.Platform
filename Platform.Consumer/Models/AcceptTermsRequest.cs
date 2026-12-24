namespace Platform.Consumer.Models;

public sealed class AcceptTermsRequest
{
    public int? TermsVersion { get; set; }

    /// <summary>
    /// Only asked from an account older than the age check. Checked, never stored.
    /// </summary>
    public DateOnly? BirthDate { get; set; }
}
