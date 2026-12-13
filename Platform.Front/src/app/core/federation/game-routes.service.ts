import { inject, Injectable, LOCALE_ID } from "@angular/core";
import { Router } from "@angular/router";
import { GameDto } from "@features/games/dto/game.dto";
import { Game } from "@features/games/models/game.model";
import { environment } from "environments/environment";
import { withGameRoutes } from "./game-routes";

/** Gives the router the games registered on the Platform. The shell itself knows none. */
@Injectable({ providedIn: "root" })
export class GameRoutesService {
    private readonly router = inject(Router);
    private readonly locale = inject(LOCALE_ID);

    /**
     * Runs before the first navigation, so a link straight into a game resolves. Uses `fetch` rather
     * than `HttpClient`: its interceptor would toast and redirect before the shell is on screen. When
     * the Platform does not answer, the shell starts without games and `GamesStore` adds them later.
     */
    public async load(): Promise<void> {
        try {
            const response = await fetch(`${environment.apiUrl}/platform/games`, {
                signal: AbortSignal.timeout(5_000),
            });
            if (response.ok) {
                this.register(((await response.json()) as GameDto[]).map((dto) => Game.fromDto(dto)));
            }
        } catch (error) {
            console.warn("[federation] The game list is unreachable, starting without games", error);
        }
    }

    public register(games: Game[]): void {
        this.router.resetConfig(withGameRoutes(this.router.config, games, this.locale));
    }
}
