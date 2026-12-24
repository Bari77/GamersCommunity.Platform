export interface BanDto {
    nickname: string;
    discriminator: string;
    reason: string;
    rule?: string | null;
    beginDate: string;
    endDate?: string | null;
}
