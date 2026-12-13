import { toLocalizedLogoUrl } from "@features/games/utils/game-front-url.util";
import { parseUtcDateOrNull } from "@shared/utils/utc-date.util";
import { StaffGameDto } from "../dto/staff-game.dto";

/** Registered game as an administrator sees it, open or not. */
export class StaffGame {
    public constructor(
        public id: number,
        public title: string,
        public urlValue: string,
        public logoUrl: string,
        public genre: string,
        public lastSeenAt: Date | null,
        public isDisabled: boolean,
    ) {}

    public static fromDto(dto: StaffGameDto): StaffGame {
        return new StaffGame(
            dto.id,
            dto.title,
            dto.urlValue,
            toLocalizedLogoUrl(dto.logoUrl, dto.frontUrl),
            dto.genre,
            parseUtcDateOrNull(dto.lastSeenAt),
            dto.isDisabled,
        );
    }
}
