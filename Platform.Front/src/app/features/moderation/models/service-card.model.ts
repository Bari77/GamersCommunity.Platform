import { FrontVersions } from "./front-versions.model";
import { ServicePart } from "./service-part.model";
import { StatsDashboard } from "./stats-dashboard.model";

export type ServiceKind = "gateway" | "platform" | "game";

/** One card of the dashboard's fleet: a microservice, its images and their versions. */
export interface ServiceCard {
    key: string;
    kind: ServiceKind;
    title: string;
    logoUrl: string | null;
    online: boolean;
    parts: ServicePart[];
    /** The images of the service run different versions: a deployment is half done. */
    drift: boolean;
    lastSeenAt: Date | null;
}

/**
 * The Gateway, the Platform, then each enabled game as the dashboard lists them. Nothing here names a game.
 * Without `fronts` (still loading) the versions read by the browser are unknown.
 */
export function buildServiceCards(dashboard: StatsDashboard, fronts: FrontVersions | null): ServiceCard[] {
    return [
        card("gateway", "gateway", "Gateway", null, true, null, [{ kind: "api", version: fronts?.gateway ?? null }]),
        card("platform", "platform", "Platform", null, true, null, [
            { kind: "consumer", version: dashboard.platformVersion },
            { kind: "front", version: fronts?.shell ?? null },
        ]),
        ...dashboard.games.map((game) =>
            card(`game-${game.id}`, "game", game.title, game.logoUrl, game.available, game.lastSeenAt, [
                { kind: "consumer", version: game.version },
                { kind: "front", version: fronts?.games[game.id] ?? null },
            ]),
        ),
    ];
}

function card(
    key: string,
    kind: ServiceKind,
    title: string,
    logoUrl: string | null,
    online: boolean,
    lastSeenAt: Date | null,
    parts: ServicePart[],
): ServiceCard {
    const known = new Set(parts.map((p) => p.version).filter((v): v is string => v !== null));
    return { key, kind, title, logoUrl, online, parts, drift: known.size > 1, lastSeenAt };
}
