export interface GameLinkDto {
    /** Relative to the root of the game. */
    path: string;
    query?: Record<string, string> | null;
    activePrefix?: string | null;
    /** Text by language, `en` always present. */
    label: Record<string, string>;
}
