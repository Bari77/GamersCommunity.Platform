import { gameAclSuffix, toAclRoles } from "./acl-roles.util";

describe("gameAclSuffix", () => {
    it("turns the game slug into a suffix", () => {
        expect(gameAclSuffix("/some-new-game")).toBe("some_new_game");
    });
});

describe("toAclRoles", () => {
    it("always includes the base user role", () => {
        expect(toAclRoles([], [])).toEqual(["user"]);
    });

    it("expands site admin into admin + moderator", () => {
        expect(toAclRoles(["Admin"], [])).toEqual(jasmine.arrayContaining(["user", "admin", "moderator"]));
    });

    it("maps game moderator codes onto per-game ACL roles", () => {
        const roles = toAclRoles([], [{ gameUrlValue: "/chess-arena", code: "moderator" }]);
        expect(roles).toContain("moderator_chess_arena");
        expect(roles).not.toContain("admin_chess_arena");
    });

    it("expands game admin into admin + moderator for that game", () => {
        const roles = toAclRoles([], [{ gameUrlValue: "/some-new-game", code: "admin" }]);
        expect(roles).toEqual(jasmine.arrayContaining(["admin_some_new_game", "moderator_some_new_game"]));
    });
});
