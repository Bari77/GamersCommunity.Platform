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
    available: boolean;
    stats: GameStat[];
}

/** Figures of the administration dashboard. */
export class StatsDashboard {
    public constructor(
        public generatedAt: Date,
        public community: CommunityStatsDto,
        public days: StatsDayDto[],
        public moderation: ModerationStatsDto,
        public social: SocialStatsDto,
        public games: GameStats[],
    ) {}

    public static fromDto(dto: StatsDashboardDto): StatsDashboard {
        return new StatsDashboard(
            parseUtcDate(dto.generatedAt),
            dto.community,
            dto.days,
            dto.moderation,
            dto.social,
            dto.games.map((game) => ({
                id: game.id,
                title: game.title,
                logoUrl: toLocalizedLogoUrl(game.logoUrl, game.frontUrl ?? null),
                available: game.available,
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
