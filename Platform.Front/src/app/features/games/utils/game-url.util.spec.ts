import { toGameApiSegment, toGameRootPath } from "./game-url.util";

describe("game-url utils", () => {
    it("strips slashes and hyphens for the Gateway API segment", () => {
        expect(toGameApiSegment("/chess-arena/")).toBe("chessarena");
        expect(toGameApiSegment("some-new-game")).toBe("somenewgame");
    });

    it("normalizes the front route root with a leading slash", () => {
        expect(toGameRootPath("chess-arena")).toBe("/chess-arena");
        expect(toGameRootPath("/some-new-game/")).toBe("/some-new-game");
    });
});
