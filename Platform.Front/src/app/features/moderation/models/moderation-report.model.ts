import { deletedUserLabel } from "@features/users/utils/deleted-user.util";
import { parseUtcDate } from "@shared/utils/utc-date.util";
import { ReportDto } from "../dto/report.dto";

const EMPTY_ID = "00000000-0000-0000-0000-000000000000";

export class ModerationReport {
    public constructor(
        public publicId: string,
        public reporterPublicId: string,
        public reporterNickname: string,
        public reporterDiscriminator: string,
        public targetPublicId: string,
        public targetNickname: string,
        public targetDiscriminator: string,
        public targetAvatarUrl: string,
        public reason: string,
        public status: string,
        public linkUrl: string | null,
        public creationDate: Date,
        public rule: string | null = null,
        public details: string | null = null,
        public visitorName: string | null = null,
        public visitorEmail: string | null = null,
    ) {}

    /** The public form names a page, not a player. */
    public get hasTarget(): boolean {
        return this.targetPublicId !== EMPTY_ID;
    }

    public get isFromVisitor(): boolean {
        return this.reporterPublicId === EMPTY_ID && !this.hasTarget;
    }

    /** Same short form as the receipt of the public form. */
    public get reference(): string {
        return this.publicId.slice(0, 8).toUpperCase();
    }

    public get targetLabel(): string {
        return this.targetNickname ? `${this.targetNickname}#${this.targetDiscriminator}` : deletedUserLabel();
    }

    public get reporterLabel(): string {
        return this.reporterNickname ? `${this.reporterNickname}#${this.reporterDiscriminator}` : deletedUserLabel();
    }

    public static fromDto(dto: ReportDto): ModerationReport {
        return new ModerationReport(
            dto.publicId,
            dto.reporterPublicId,
            dto.reporterNickname,
            dto.reporterDiscriminator,
            dto.targetPublicId,
            dto.targetNickname,
            dto.targetDiscriminator,
            dto.targetAvatarUrl,
            dto.reason,
            dto.status,
            dto.linkUrl ?? null,
            parseUtcDate(dto.creationDate),
            dto.rule ?? null,
            dto.details ?? null,
            dto.visitorName ?? null,
            dto.visitorEmail ?? null,
        );
    }
}
