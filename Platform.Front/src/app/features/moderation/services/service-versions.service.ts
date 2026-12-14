import { HttpBackend, HttpClient } from "@angular/common/http";
import { inject, Injectable } from "@angular/core";
import { environment } from "environments/environment";
import { catchError, forkJoin, map, Observable, of } from "rxjs";
import { VersionDto } from "../dto/version.dto";
import { FrontVersions } from "../models/front-versions.model";
import { GameStats } from "../models/stats-dashboard.model";

/**
 * Versions the browser reads itself: the Gateway's (signed-in readers only) and the version.json that each front
 * image carries. A version that cannot be read is null: an unreachable front, or one served by `ng serve`.
 */
@Injectable({ providedIn: "root" })
export class ServiceVersionsService {
    private readonly http = inject(HttpClient);
    /** Fronts are plain files: no token, so that another origin needs no preflight. */
    private readonly files = new HttpClient(inject(HttpBackend));

    public read(games: GameStats[]): Observable<FrontVersions> {
        const gameVersions = games.map((game) =>
            game.frontUrl
                ? this.front(game.frontUrl).pipe(map((version) => [game.id, version] as const))
                : of([game.id, null] as const),
        );

        return forkJoin({
            gateway: this.version(this.http.get<VersionDto>(`${environment.apiUrl}/gateway/version`)),
            shell: this.front(""),
            games: gameVersions.length ? forkJoin(gameVersions) : of([]),
        }).pipe(map(({ gateway, shell, games }) => ({ gateway, shell, games: Object.fromEntries(games) })));
    }

    private front(root: string): Observable<string | null> {
        return this.version(this.files.get<VersionDto>(`${root.replace(/\/+$/, "")}/version.json`));
    }

    private version(request: Observable<VersionDto | null>): Observable<string | null> {
        return request.pipe(
            map((dto) => (typeof dto?.version === "string" && dto.version.trim()) || null),
            catchError(() => of(null)),
        );
    }
}
