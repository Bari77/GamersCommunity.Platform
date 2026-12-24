export interface CreateSanctionRequestDto {
    targetPublicId: string;
    kind: string;
    entitled: string;
    rule: string;
    endDate?: string | null;
}
