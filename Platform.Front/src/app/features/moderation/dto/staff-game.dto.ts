export interface StaffGameDto {
    id: number;
    title: string;
    urlValue: string;
    logoUrl: string;
    frontUrl: string | null;
    genre: string;
    lastSeenAt: string | null;
    isDisabled: boolean;
}
