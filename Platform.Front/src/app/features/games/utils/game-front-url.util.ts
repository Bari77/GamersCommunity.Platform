/**
 * Root of a game's front in the language of the page. A production build holds one folder per language
 * and `ng serve` none, for the shell and for the games alike: `https://gc.test/fr-FR/` reads the game
 * under `fr-FR/` too.
 */
export function toLocalizedFrontUrl(frontUrl: string, baseUri = document.baseURI): string {
    const folder = new URL(".", baseUri).pathname.split("/").at(-2);
    const root = frontUrl.replace(/\/+$/, "");
    return folder ? `${root}/${folder}` : root;
}

/** Same for the logo, which the game announces as an absolute URL. */
export function toLocalizedLogoUrl(logoUrl: string, frontUrl: string | null, baseUri = document.baseURI): string {
    return frontUrl && logoUrl.startsWith(frontUrl)
        ? `${toLocalizedFrontUrl(frontUrl, baseUri)}${logoUrl.slice(frontUrl.length)}`
        : logoUrl;
}
