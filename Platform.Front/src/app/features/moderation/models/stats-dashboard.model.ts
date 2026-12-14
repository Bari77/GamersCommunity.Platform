import { toLocalizedLogoUrl } from "@features/games/utils/game-front-url.util";
import { parseUtcDate } from "@shared/utils/utc-date.util";
import {
    CommunityStatsDto,
    GameStatDto,
    ModerationStatsDto,
    SocialStatsDto,
    StatsDashboardDto,
    StatsDayDto,
} from "../dto/stats-dashboard.dto";

/** One figure a game reported, with its label in every language the game wrote. */
export interface GameStat {
    key: string;
    label: Record<string, string>;
    value: number;
    unit: "count" | "percent";
    last30Days: number | null;
}

export interface GameStats {
    id: number;
    title: string;
    logoUrl: string;
    /** Root of the game's front, which holds its version.json; null when the game never told it. */
    frontUrl: string | null;
    available: boolean;
    /** Version of the game's microservice, from its last announcement. */
    version: string | null;
    lastSeenAt: Date | null;
    stats: GameStat[];
}

/** Figures of the administration dashboard. */
export class StatsDashboard {
    public constructor(
        public generatedAt: Date,
        public platformVersion: string | null,
        public community: CommunityStatsDto,
        public days: StatsDayDto[],
        public moderation: ModerationStatsDto,
        public social: SocialStatsDto,
        public games: GameStats[],
    ) {}

    public static fromDto(dto: StatsDashboardDto): StatsDashboard {
        return new StatsDashboard(
            parseUtcDate(dto.generatedAt),
            dto.platformVersion || null,
            dto.community,
            dto.days,
            dto.moderation,
            dto.social,
            dto.games.map((game) => ({
                id: game.id,
                title: game.title,
                logoUrl: toLocalizedLogoUrl(game.logoUrl, game.frontUrl ?? null),
                frontUrl: game.frontUrl || null,
                available: game.available,
                version: game.version || null,
                lastSeenAt: game.lastSeenAt ? parseUtcDate(game.lastSeenAt) : null,
                stats: game.stats.map(toGameStat),
            })),
        );
    }
}

/** Label of a game's figure in the reader's language, English otherwise. */
export function gameStatLabel(stat: GameStat, locale: string): string {
    return stat.label[locale.split("-")[0]] ?? stat.label["en"] ?? stat.key;
}

function toGameStat(dto: GameStatDto): GameStat {
    return {
        key: dto.key,
        label: dto.label,
        value: dto.value,
        unit: dto.unit,
        last30Days: dto.last30Days ?? null,
    };
}
