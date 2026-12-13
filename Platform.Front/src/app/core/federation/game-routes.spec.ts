import { Routes } from "@angular/router";
import { gameAvailableGuard } from "@core/guards/game-available.guard";
import { GameDto } from "@features/games/dto/game.dto";
import { Game } from "@features/games/models/game.model";
import { withGameRoutes } from "./game-routes";

describe("withGameRoutes", () => {
    const shell: Routes = [
        { path: "users", children: [] },
        { path: "**", redirectTo: "/home" },
    ];

    function game(overrides: Partial<GameDto> = {}): Game {
        return Game.fromDto({
            id: 1,
            title: "Chess Arena",
            urlValue: "/chess-arena",
            logoUrl: "http://localhost:4300/logo.png",
            idType: 1,
            front: {
                url: "http://localhost:4300",
                remote: "chessArena",
                module: "./Routes",
                export: "chessArenaRoutes",
            },
            navigation: [
                {
                    path: "/search",
                    query: { type: "clubs" },
                    activePrefix: "/clubs",
                    label: { en: "Clubs", fr: "Cercles" },
                },
                { path: "/sheet", label: { en: "My profile" } },
            ],
            search: { path: "/search", label: { en: "Search", fr: "Rechercher" } },
            ...overrides,
        });
    }

    it("routes a registered game before the catch-all", () => {
        const routes = withGameRoutes(shell, [game()], "en-US");

        expect(routes.map((route) => route.path)).toEqual(["users", "chess-arena", "**"]);
        expect(routes[1].canActivate).toEqual([gameAvailableGuard]);
        expect(routes[1].loadChildren).toBeTruthy();
        expect(routes[1].data).toEqual({
            breadcrumb: "Chess Arena",
            gameNav: [
                {
                    path: "/chess-arena/search",
                    queryParams: { type: "clubs" },
                    activePrefix: "/chess-arena/clubs",
                    label: "Clubs",
                },
                { path: "/chess-arena/sheet", label: "My profile" },
            ],
            gameSearch: { path: "/chess-arena/search", label: "Search" },
        });
    });

    it("speaks the language of the site, or English when the game does not", () => {
        const data = withGameRoutes(shell, [game()], "fr-FR")[1].data!;

        expect(data["gameNav"].map((link: { label: string }) => link.label)).toEqual(["Cercles", "My profile"]);
        expect(data["gameSearch"].label).toBe("Rechercher");
    });

    it("keeps the routes already there, and never lets a game take a shell path", () => {
        const first = withGameRoutes(shell, [game()], "en-US");
        const second = withGameRoutes(first, [game(), game({ urlValue: "/users" })], "en-US");

        expect(second.map((route) => route.path)).toEqual(["users", "chess-arena", "**"]);
        expect(second[1]).toBe(first[1]);
    });

    it("accepts a game without sections or search", () => {
        const data = withGameRoutes(shell, [game({ navigation: null, search: null })], "en-US")[1].data!;

        expect(data["gameNav"]).toEqual([]);
        expect(data["gameSearch"]).toBeNull();
    });
});
