namespace Platform.Database.Models;

/// <summary>
/// Keeps a banned player from signing up again with the address of the account they deleted. Holds a keyed hash of
/// the address, never the address, and only as long as the ban runs.
/// </summary>
public class BannedEmail
{
    public int Id { get; set; }

    /// <summary>Nameless row of the banned player: lifting their ban frees the address.</summary>
    public int IdUser { get; set; }

    public string Fingerprint { get; set; } = null!;

    /// <summary>End of the ban, null when it is permanent.</summary>
    public DateTime? EndDate { get; set; }
}
