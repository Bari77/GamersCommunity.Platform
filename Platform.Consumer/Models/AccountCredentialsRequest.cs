namespace Platform.Consumer.Models;

/// <summary>
/// Email and password typed by a player.
/// </summary>
public class AccountCredentialsRequest
{
    public string? Email { get; set; }

    public string? Password { get; set; }
}
