namespace Platform.Database.Models;

/// <summary>
/// A signed-in browser. Only the hash of its refresh token is stored; deleting the row ends the session.
/// </summary>
public class AccountSession
{
    public Guid Id { get; set; }

    public Guid IdAccount { get; set; }

    public string TokenHash { get; set; } = null!;

    public DateTime CreationDate { get; set; }

    public DateTime ExpirationDate { get; set; }

    public virtual Account IdAccountNavigation { get; set; } = null!;
}
