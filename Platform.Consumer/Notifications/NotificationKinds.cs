namespace Platform.Consumer.Notifications;

public static class NotificationKinds
{
    public const string FriendRequest = "friend_request";
    public const string FriendAccepted = "friend_accepted";
    public const string Message = "message";
    public const string EventRsvp = "event_rsvp";
    public const string ContentApproval = "content_approval";
    public const string GuildRequest = "guild_request";
    public const string Lfg = "lfg";
    public const string Sanction = "sanction";
    public const string Report = "report";
    public const string ContentRemoved = "content_removed";

    /// <summary>
    /// Platform kinds a user can turn off in their notification preferences, in the order shown. The others (sanctions,
    /// removals, answers to a report) always reach the user.
    /// </summary>
    public static readonly IReadOnlyList<string> Configurable = [FriendRequest, FriendAccepted];
}
