import { Route, Routes } from "@angular/router";
import { GameRemoteShellComponent } from "@core/federation/components/game-remote-shell/game-remote-shell.component";
import { loadRemoteRoutes } from "@core/federation/load-remote-routes";
import { gameAvailableGuard } from "@core/guards/game-available.guard";
import { GameLink } from "@core/layout/context-bar/game-link.model";
import { GameLinkDto } from "@features/games/dto/game-link.dto";
import { Game } from "@features/games/models/game.model";
import { toGameRootPath } from "@features/games/utils/game-url.util";

/**
 * Adds the games the shell does not route yet, before the catch-all. Routes already there are kept
 * as they are: the router holds what it loaded on them, and a shell path always wins over a game.
 */
export function withGameRoutes(routes: Routes, games: Game[], locale: string): Routes {
    const known = new Set(routes.map((route) => route.path));
    const added = games.map((game) => gameRoute(game, locale)).filter((route) => !known.has(route.path));
    const catchAll = routes.findIndex((route) => route.path === "**");
    const end = catchAll < 0 ? routes.length : catchAll;

    return [...routes.slice(0, end), ...added, ...routes.slice(end)];
}

function gameRoute(game: Game, locale: string): Route {
    const root = toGameRootPath(game.urlValue);

    return {
        path: root.slice(1),
        canActivate: [gameAvailableGuard],
        component: GameRemoteShellComponent,
        data: {
            breadcrumb: game.title,
            gameNav: game.navigation.map((link) => toGameLink(link, root, locale)),
            gameSearch: game.search ? toGameLink(game.search, root, locale) : null,
        },
        loadChildren: () => loadRemoteRoutes(game.front),
    };
}

function toGameLink(link: GameLinkDto, root: string, locale: string): GameLink {
    return {
        path: `${root}${link.path}`,
        label: link.label[locale.split("-")[0]] ?? link.label["en"],
        ...(link.query ? { queryParams: link.query } : {}),
        ...(link.activePrefix ? { activePrefix: `${root}${link.activePrefix}` } : {}),
    };
}
