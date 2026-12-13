export interface AccessTokenDto {
    accountId: string;
    accessToken: string;
    /** Seconds. */
    expiresIn: number;
}
