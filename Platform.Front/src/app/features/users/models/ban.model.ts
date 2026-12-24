import { parseUtcDate, parseUtcDateOrNull } from "@shared/utils/utc-date.util";
import { BanDto } from "../dto/ban.dto";

export class Ban {
    public constructor(
        public handle: string,
        public reason: string,
        public rule: string | null,
        public beginDate: Date,
        public endDate: Date | null,
    ) {}

    public static fromDto(dto: BanDto): Ban {
        return new Ban(
            `${dto.nickname}#${dto.discriminator}`,
            dto.reason,
            dto.rule ?? null,
            parseUtcDate(dto.beginDate),
            parseUtcDateOrNull(dto.endDate),
        );
    }
}
