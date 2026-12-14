import { Environment } from "@core/models/environment.model";

/** Replaces environment.ts in the staging image (Dockerfile, APP_ENV=staging). */
export const environment: Environment = {
    production: true,
    apiUrl: "https://gc-api-staging.bariserv.net/api",
    hubUrl: "https://gc-api-staging.bariserv.net/hubs/messenger",
    assetsBaseUrl: "https://host.bariserv.net/GamersCommunity",
    avatarMinId: 1,
    avatarMaxId: 12,
    groupAvatarMinId: 1,
    groupAvatarMaxId: 18,
    googleClientId: "",
};
