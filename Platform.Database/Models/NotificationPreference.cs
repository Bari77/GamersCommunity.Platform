using GamersCommunity.Core.Database;

namespace Platform.Database.Models;

/// <summary>
/// Choice of a user about one source of notifications (the platform or a game) or one kind of it.
/// </summary>
/// <remarks>
/// A row without <see cref="Kind"/> switches the whole source; a row with one switches that kind. Without a row the
/// kind's default applies.
/// </remarks>
public partial class NotificationPreference : IKeyTable
{
    public int Id { get; set; }

    public DateTime CreationDate { get; set; }

    public DateTime ModificationDate { get; set; }

    public int IdUser { get; set; }

    /// <summary>
    /// Game the preference applies to, or null for the platform's own notifications.
    /// </summary>
    public int? IdGame { get; set; }

    /// <summary>
    /// Kind of notification, or null for every kind of the source.
    /// </summary>
    public string? Kind { get; set; }

    public bool IsEnabled { get; set; }

    public virtual User IdUserNavigation { get; set; } = null!;

    public virtual Game? IdGameNavigation { get; set; }
}
