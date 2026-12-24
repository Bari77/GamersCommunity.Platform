/** Signs what a player leaves behind them: the API gives them an empty nickname. */
export function deletedUserLabel(): string {
    return $localize`:@@users.deletedAccount:Deleted account`;
}

/** Nickname to show, whether the player still has an account or not. */
export function nicknameOrDeleted(nickname: string | null | undefined): string {
    return nickname?.trim() ? nickname : deletedUserLabel();
}
