import { GameDto } from "../dto/game.dto";
import { GameFrontDto } from "../dto/game-front.dto";
import { GameLinkDto } from "../dto/game-link.dto";
import { toLocalizedLogoUrl } from "../utils/game-front-url.util";

export class Game {
    public constructor(
        public id: number,
        public title: string,
        public urlValue: string,
        public logoUrl: string,
        public idType: number,
        public front: GameFrontDto,
        public navigation: GameLinkDto[],
        public search: GameLinkDto | null,
    ) {}

    public static fromDto(dto: GameDto): Game {
        return new Game(
            dto.id,
            dto.title,
            dto.urlValue,
            toLocalizedLogoUrl(dto.logoUrl, dto.front.url),
            dto.idType,
            dto.front,
            dto.navigation ?? [],
            dto.search ?? null,
        );
    }
}
