namespace Platform.Consumer.Models;

/// <summary>
/// What the Gateway needs to sign an access token and to set the refresh cookie.
/// </summary>
public sealed class AccountSessionDto
{
    public Guid AccountId { get; init; }

    public string Email { get; init; } = "";

    public string RefreshToken { get; init; } = "";

    public DateTime ExpirationDate { get; init; }
}
