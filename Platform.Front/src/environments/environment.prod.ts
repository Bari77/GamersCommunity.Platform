import { Environment } from "@core/models/environment.model";

/** Replaces environment.ts in the prod image (Dockerfile, APP_ENV=prod). */
export const environment: Environment = {
    production: true,
    apiUrl: "https://gc-api.bariserv.net/api",
    hubUrl: "https://gc-api.bariserv.net/hubs/messenger",
    assetsBaseUrl: "https://host.bariserv.net/GamersCommunity",
    avatarMinId: 1,
    avatarMaxId: 12,
    groupAvatarMinId: 1,
    groupAvatarMaxId: 18,
    googleClientId: "",
};
