import { hasReachedAge, todayIso } from "./birth-date.util";

describe("birth date", () => {
    const now = new Date(2026, 11, 24, 23, 30);

    it("reads the day in the visitor's time zone", () => {
        expect(todayIso(now)).toBe("2026-12-24");
    });

    it("counts the birthday itself", () => {
        expect(hasReachedAge("2011-12-24", 15, now)).toBeTrue();
        expect(hasReachedAge("2011-12-25", 15, now)).toBeFalse();
        expect(hasReachedAge("1990-01-31", 15, now)).toBeTrue();
    });
});
