import { parseUtcDate } from "@shared/utils/utc-date.util";
import { ReportReceiptDto } from "../dto/report-receipt.dto";

export class ReportReceipt {
    public constructor(
        public publicId: string,
        public creationDate: Date,
    ) {}

    /** Short enough to be quoted in a message. */
    public get reference(): string {
        return this.publicId.slice(0, 8).toUpperCase();
    }

    public static fromDto(dto: ReportReceiptDto): ReportReceipt {
        return new ReportReceipt(dto.publicId, parseUtcDate(dto.creationDate));
    }
}
