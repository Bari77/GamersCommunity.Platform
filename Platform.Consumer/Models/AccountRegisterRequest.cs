namespace Platform.Consumer.Models;

/// <summary>
/// Sign-up form of an account with a password.
/// </summary>
public sealed class AccountRegisterRequest : AccountCredentialsRequest
{
    /// <summary>
    /// Checked, never stored.
    /// </summary>
    public DateOnly? BirthDate { get; set; }

    public int? TermsVersion { get; set; }
}
