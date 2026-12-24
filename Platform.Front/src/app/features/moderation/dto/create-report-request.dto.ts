export interface CreateReportRequestDto {
    targetPublicId: string;
    reason: string;
    rule?: string | null;
    linkUrl?: string | null;
}
