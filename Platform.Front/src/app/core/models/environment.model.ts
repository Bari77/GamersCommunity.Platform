export interface Environment {
    production: boolean;
    apiUrl: string;
    hubUrl: string;
    assetsBaseUrl: string;
    avatarMinId: number;
    avatarMaxId: number;
    groupAvatarMinId: number;
    groupAvatarMaxId: number;
    /** OAuth client id, the same as in the Gateway. The Google button is hidden while it is empty. */
    googleClientId: string;
}
