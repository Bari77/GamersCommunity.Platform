import { toLocalizedFrontUrl, toLocalizedLogoUrl } from "./game-front-url.util";

describe("game front URLs", () => {
    const front = "https://chess.test/arena";

    it("follow the language folder of a production build", () => {
        const base = "https://gc.test/fr-FR/";

        expect(toLocalizedFrontUrl(front, base)).toBe("https://chess.test/arena/fr-FR");
        expect(toLocalizedLogoUrl(`${front}/logo.png`, front, base)).toBe("https://chess.test/arena/fr-FR/logo.png");
    });

    it("stay at the root under ng serve", () => {
        const base = "http://localhost:4200/";

        expect(toLocalizedFrontUrl(`${front}/`, base)).toBe(front);
        expect(toLocalizedLogoUrl(`${front}/logo.png`, front, base)).toBe(`${front}/logo.png`);
    });

    it("leave a logo alone when the front is unknown or hosts it elsewhere", () => {
        const base = "https://gc.test/fr-FR/";

        expect(toLocalizedLogoUrl("https://cdn.test/logo.png", front, base)).toBe("https://cdn.test/logo.png");
        expect(toLocalizedLogoUrl("https://cdn.test/logo.png", null, base)).toBe("https://cdn.test/logo.png");
    });
});
