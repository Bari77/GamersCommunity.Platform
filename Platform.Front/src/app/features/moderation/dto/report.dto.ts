export interface ReportDto {
    publicId: string;
    reporterPublicId: string;
    reporterNickname: string;
    reporterDiscriminator: string;
    targetPublicId: string;
    targetNickname: string;
    targetDiscriminator: string;
    targetAvatarUrl: string;
    reason: string;
    rule?: string | null;
    details?: string | null;
    visitorName?: string | null;
    visitorEmail?: string | null;
    status: string;
    linkUrl?: string | null;
    creationDate: string;
}
