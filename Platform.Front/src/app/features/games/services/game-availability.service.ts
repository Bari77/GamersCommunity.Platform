import { HttpClient } from "@angular/common/http";
import { inject, Injectable } from "@angular/core";
import { environment } from "environments/environment";
import { catchError, map, Observable, of } from "rxjs";
import { toGameApiSegment } from "../utils/game-url.util";
import { GatewayAvailabilityDto } from "../dto/gateway-availability.dto";

/**
 * Gateway probe outside the Platform CRUD base path — intentionally not a BaseService subclass
 * (absolute `/gateway/availability`, not `/platform/...`).
 */
@Injectable({ providedIn: "root" })
export class GameAvailabilityService {
    private readonly http = inject(HttpClient);

    /** A game the Gateway does not list is closed. Without any answer (`null`), games stay open. */
    public static isAvailable(statuses: Map<string, boolean> | null, urlValue: string): boolean {
        return statuses === null || statuses.get(toGameApiSegment(urlValue).toLowerCase()) === true;
    }

    public list(): Observable<Map<string, boolean> | null> {
        return this.http.get<GatewayAvailabilityDto>(`${environment.apiUrl}/gateway/availability`).pipe(
            map((dto) => {
                const statuses = new Map<string, boolean>();
                for (const item of dto.items ?? []) {
                    statuses.set(item.id.toLowerCase(), item.available);
                }
                return statuses;
            }),
            catchError(() => of(null)),
        );
    }
}
