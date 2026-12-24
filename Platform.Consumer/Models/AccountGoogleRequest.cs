namespace Platform.Consumer.Models;

/// <summary>
/// Google identity whose token the Gateway has already verified.
/// </summary>
public class AccountGoogleRequest
{
    /// <summary>
    /// <c>sub</c> claim: the only stable identifier of a Google account.
    /// </summary>
    public string? Subject { get; set; }

    public string? Email { get; set; }

    public bool EmailVerified { get; set; }

    /// <summary>
    /// Password of the existing account, when the player links it to Google.
    /// </summary>
    public string? Password { get; set; }

    /// <summary>
    /// Asked, with <see cref="TermsVersion"/>, when this sign-in creates the account. Checked, never stored.
    /// </summary>
    public DateOnly? BirthDate { get; set; }

    public int? TermsVersion { get; set; }
}
