namespace Platform.Database.Models;

/// <summary>
/// One row per user and per UTC day the user opened a session. It is what the administration dashboard counts
/// daily, weekly and monthly active users and retention from; <see cref="User.LastConnection"/> only keeps the latest.
/// </summary>
public class UserActivityDay
{
    public int IdUser { get; set; }

    public DateOnly Day { get; set; }

    public virtual User IdUserNavigation { get; set; } = null!;
}
