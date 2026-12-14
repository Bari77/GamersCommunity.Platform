/** Versions that the browser reads itself: the Gateway's and each front's (its version.json). */
export interface FrontVersions {
    gateway: string | null;
    shell: string | null;
    /** By game id. */
    games: Record<number, string | null>;
}
