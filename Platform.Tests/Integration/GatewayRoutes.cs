namespace Platform.Tests.Integration;

/// <summary>
/// What the Gateway routes to <c>platform_queue</c>, plus the actions the games and <c>/api/auth/*</c> call over the bus.
/// Keep it in step with <c>GatewayRouting</c> in the Gateway settings.
/// </summary>
internal static class GatewayRoutes
{
    public static readonly IReadOnlyList<(string Type, string Resource, string[] Actions)> All =
    [
        ("INFRA", "Health", ["Check"]),
        ("DATA", "Users", ["Load", "Search", "Get", "Update", "Touch", "StaffList", "StaffGet", "Sanctions", "AcceptTerms"]),
        ("DATA", "Accounts", ["Register", "Login", "Google", "Refresh", "Logout", "Delete"]),
        ("DATA", "AccountData", ["GetExport", "GetDeletionPreview", "GetBan"]),
        ("DATA", "Countries", ["List"]),
        ("DATA", "GameTypes", ["List"]),
        ("DATA", "Games", ["List", "StaffList", "Update"]),
        ("DATA", "Stats", ["Dashboard"]),
        ("DATA", "Events", ["List", "Get"]),
        ("DATA", "Friends", ["List", "Get", "Create", "Update", "Delete", "ARE_FRIENDS"]),
        ("DATA", "Conversations",
        [
            "List", "Get", "Create", "Update", "AddMembers", "RemoveMembers", "Delete",
            "ENSURE_GUILD", "ADD_GUILD_MEMBER", "REMOVE_GUILD_MEMBER", "DELETE_GUILD",
        ]),
        ("DATA", "Messages", ["Get", "Create", "MarkRead", "ListThread"]),
        ("DATA", "EventsUsersInterests", ["List", "Get", "Create", "Update"]),
        ("DATA", "Posts", ["List", "Get", "Create", "Update", "Delete"]),
        ("DATA", "Notifications", ["List", "Update", "MarkAllRead"]),
        ("DATA", "NotificationPreferences", ["List", "Set"]),
        ("DATA", "Banned", ["List", "Create", "Update"]),
        ("DATA", "Reports", ["Create", "Submit", "List", "Count", "Update"]),
        ("DATA", "UserSiteRoles", ["Update"]),
        ("DATA", "UserGameRoles", ["Update"]),
    ];
}
