import { TestBed } from "@angular/core/testing";
import { provideRouter, Router } from "@angular/router";
import { environment } from "environments/environment";
import { GameRoutesService } from "./game-routes.service";

describe("GameRoutesService", () => {
    let service: GameRoutesService;
    let router: Router;

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideRouter([{ path: "**", redirectTo: "/home" }])] });
        service = TestBed.inject(GameRoutesService);
        router = TestBed.inject(Router);
    });

    function paths(): (string | undefined)[] {
        return router.config.map((route) => route.path);
    }

    it("adds the games the Platform lists", async () => {
        const front = { url: "http://localhost:4300", remote: "chess", module: "./Routes", export: "chessRoutes" };
        const games = [{ id: 1, title: "Chess", urlValue: "/chess", logoUrl: "", idType: 1, front }];
        const call = spyOn(window, "fetch").and.resolveTo(new Response(JSON.stringify(games)));

        await service.load();

        expect(call.calls.mostRecent().args[0]).toBe(`${environment.apiUrl}/platform/games`);
        expect(paths()).toEqual(["chess", "**"]);
    });

    it("starts without games when the Platform is down", async () => {
        spyOn(console, "warn");
        const call = spyOn(window, "fetch").and.rejectWith(new TypeError("Failed to fetch"));
        await service.load();
        call.and.resolveTo(new Response("", { status: 503 }));
        await service.load();

        expect(paths()).toEqual(["**"]);
    });
});
