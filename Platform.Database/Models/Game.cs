using GamersCommunity.Core.Database;

namespace Platform.Database.Models;

public partial class Game : IKeyTable
{
    public int Id { get; set; }

    public DateTime CreationDate { get; set; }

    public DateTime ModificationDate { get; set; }

    public string Title { get; set; } = null!;

    public string UrlValue { get; set; } = null!;

    public string Picture { get; set; } = null!;

    public int IdType { get; set; }

    /// <summary>
    /// Last manifest announced by the game (JSON), or null when it never introduced itself.
    /// </summary>
    public string? Manifest { get; set; }

    /// <summary>
    /// UTC time of the last announcement, refreshed about once a minute.
    /// </summary>
    public DateTime? LastSeenAt { get; set; }

    /// <summary>
    /// True when an administrator withdrew the game. It then stays out of the site even if it keeps running.
    /// </summary>
    public bool IsDisabled { get; set; }

    public virtual GameType IdTypeNavigation { get; set; } = null!;
}
