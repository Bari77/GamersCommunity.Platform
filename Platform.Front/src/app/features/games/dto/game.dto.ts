import { GameFrontDto } from "./game-front.dto";
import { GameLinkDto } from "./game-link.dto";

export interface GameDto {
    id: number;
    title: string;
    urlValue: string;
    logoUrl: string;
    idType: number;
    front: GameFrontDto;
    navigation?: GameLinkDto[] | null;
    search?: GameLinkDto | null;
}
