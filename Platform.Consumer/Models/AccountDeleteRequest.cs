namespace Platform.Consumer.Models;

/// <summary>
/// Deletion of an account, sent by the Gateway only. The player proves it is them with one of the two.
/// </summary>
public class AccountDeleteRequest
{
    /// <summary>Account of the access token.</summary>
    public Guid AccountId { get; set; }

    public string? Password { get; set; }

    /// <summary>Subject of the Google token the Gateway has just verified.</summary>
    public string? GoogleSubject { get; set; }
}
