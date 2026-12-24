/** A guild or team the player leads. */
export interface Leadership {
    game: string;
    group: string;
    /** Next leader, or null when the group is disbanded. */
    successor: string | null;
}
