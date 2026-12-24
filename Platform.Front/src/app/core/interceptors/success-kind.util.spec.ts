import { SuccessKind, successKindOf } from "./success-kind.util";

describe("successKindOf", () => {
    const cases: [string, string, SuccessKind | null][] = [
        ["PUT", "/platform/users/42", "saved"],
        ["POST", "/platform/sanctions", "created"],
        ["DELETE", "/platform/friends/42", "deleted"],
        ["PUT", "/platform/conversations/42", "saved"],
        ["POST", "/platform/conversations/42/actions/AddMembers", "done"],
        ["POST", "/anygame/PlayerPictures/actions/Create", "created"],
        ["POST", "/anygame/Teams/actions/SetRank", "saved"],
        ["POST", "/anygame/Teams/actions/Disband", "deleted"],
        ["POST", "/anygame/Teams/actions/Leave", "done"],
        ["POST", "/anygame/Players/actions/Load", "created"],
        ["POST", "/anygame/LfgAds/actions/Report", "done"],
        ["POST", "/anygame/Whatever/actions/BrandNew", "done"],

        ["GET", "/platform/friends", null],
        ["POST", "/auth/login", null],
        ["POST", "/platform/users/actions/Load", null],
        ["POST", "/platform/users/actions/Touch", null],
        ["POST", "/platform/games/actions/StaffList", null],
        ["POST", "/anygame/Players/actions/Search", null],
        ["POST", "/anygame/Guilds/actions/ListPostable", null],

        ["POST", "/platform/messages", null],
        ["POST", "/platform/messages/actions/MarkRead", null],
        ["POST", "/platform/conversations", null],
        ["POST", "/anygame/LfgAds/actions/Create", null],
        ["POST", "/anygame/LfgAds/actions/Delete", null],
        ["POST", "/anygame/GamePosts/actions/Create", null],
        ["POST", "/anygame/GuildApplications/actions/Create", null],
        ["POST", "/platform/friends", null],
        ["PUT", "/platform/notifications/42", null],
        ["POST", "/platform/notificationpreferences/actions/Set", null],
        ["POST", "/platform/eventsUsersInterests", null],
        ["POST", "/anygame/GuildLinks/actions/Reorder", null],
        ["POST", "/platform/reports", "created"],
        ["POST", "/platform/reports/actions/Submit", null],
        ["POST", "/platform/users/actions/AcceptTerms", null],
    ];

    for (const [method, path, expected] of cases) {
        it(`${expected ? `confirms as ${expected}` : "stays silent on"} ${method} ${path}`, () => {
            expect(successKindOf(method, path)).toBe(expected);
        });
    }
});
