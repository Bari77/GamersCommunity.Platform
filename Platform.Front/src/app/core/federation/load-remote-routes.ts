import { loadRemoteModule } from "@angular-architects/native-federation-v4";
import { inject } from "@angular/core";
import { Router, Routes } from "@angular/router";
import { GameFrontDto } from "@features/games/dto/game-front.dto";
import { toLocalizedFrontUrl } from "@features/games/utils/game-front-url.util";
import { NbToastrService } from "@nebular/theme";

/** Connects to the remote on first visit, so a game that is down never slows the shell. */
export async function loadRemoteRoutes(front: GameFrontDto): Promise<Routes> {
    const toastr = inject(NbToastrService);
    const router = inject(Router);

    try {
        const remote = (await loadRemoteModule({
            remoteName: front.remote,
            remoteEntry: `${toLocalizedFrontUrl(front.url)}/remoteEntry.json`,
            exposedModule: front.module,
        })) as Record<string, unknown>;
        const routes = remote[front.export];
        if (!Array.isArray(routes)) {
            throw new Error(`Remote "${front.remote}" did not export routes as "${front.export}".`);
        }
        return routes as Routes;
    } catch (error) {
        console.error(`[federation] Failed to load remote "${front.remote}"`, error);
        toastr.danger(
            $localize`:@@core.federation.loadError:Could not load this game.`,
            $localize`:@@core.federation.loadErrorTitle:Game unavailable`,
            { duration: 8_000 },
        );
        void router.navigateByUrl("/home");
        return [{ path: "", pathMatch: "full", redirectTo: "/home" }];
    }
}
