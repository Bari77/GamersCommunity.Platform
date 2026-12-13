import { Route } from "@angular/router";
import { gameAvailableGuard } from "@core/guards/game-available.guard";
import { appRoutes } from "./app.routes";

describe("appRoutes", () => {
    function route(path: string): Route | undefined {
        return appRoutes.find((entry) => entry.path === path);
    }

    it("keeps the shell entry points", () => {
        expect(route("")?.redirectTo).toBe("/home");
        expect(route("home")).toBeTruthy();
        expect(route("auth")?.loadChildren).toBeTruthy();
        expect(route("users")?.loadChildren).toBeTruthy();
        expect(route("social")?.loadChildren).toBeTruthy();
        expect(route("events")?.loadChildren).toBeTruthy();
        expect(route("moderation")?.loadChildren).toBeTruthy();
        expect(route("offline")?.loadComponent).toBeTruthy();
        expect(route("**")?.redirectTo).toBe("/home");
    });

    it("names no game", () => {
        expect(appRoutes.some((entry) => entry.canActivate?.includes(gameAvailableGuard))).toBeFalse();
    });
});
