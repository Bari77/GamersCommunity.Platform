export interface RetentionDto {
    cohort: number;
    retained: number;
    rate?: number | null;
}

export interface CommunityStatsDto {
    users: number;
    newUsers7Days: number;
    newUsers30Days: number;
    activeToday: number;
    active7Days: number;
    active30Days: number;
    retention7Days: RetentionDto;
    retention30Days: RetentionDto;
}

export interface StatsDayDto {
    day: string;
    signups: number;
    active: number;
}

export interface ModerationStatsDto {
    openReports: number;
    reports30Days: number;
    handled30Days: number;
    medianHandlingHours?: number | null;
}

export interface SocialStatsDto {
    posts30Days: number;
    messages30Days: number;
    friendRequests30Days: number;
}

export interface GameStatDto {
    key: string;
    label: Record<string, string>;
    value: number;
    unit: "count" | "percent";
    last30Days?: number | null;
}

export interface GameStatsDto {
    id: number;
    title: string;
    urlValue: string;
    logoUrl: string;
    frontUrl?: string | null;
    available: boolean;
    /** Version of the game's microservice, from its last announcement. */
    version?: string | null;
    lastSeenAt?: string | null;
    stats: GameStatDto[];
}

export interface StatsDashboardDto {
    generatedAt: string;
    /** Version of the Platform consumer that computed the figures. */
    platformVersion?: string | null;
    community: CommunityStatsDto;
    days: StatsDayDto[];
    moderation: ModerationStatsDto;
    social: SocialStatsDto;
    games: GameStatsDto[];
}
