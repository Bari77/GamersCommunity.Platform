/**
 * Segment d'API du microservice d'un jeu, tel que routé par la Gateway : `/chess-arena` → `chessarena`.
 */
export function toGameApiSegment(urlValue: string): string {
    return urlValue.replace(/^\/+|\/+$/g, "").replace(/-/g, "");
}

/**
 * Racine de routage front d'un jeu, avec un slash de tête garanti : `chess-arena` → `/chess-arena`.
 */
export function toGameRootPath(urlValue: string): string {
    return `/${urlValue.replace(/^\/+|\/+$/g, "")}`;
}
