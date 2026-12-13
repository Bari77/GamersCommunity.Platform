import { Environment } from "@core/models/environment.model";

export const environment: Environment = {
    production: false,
    apiUrl: "http://localhost:5000/api",
    hubUrl: "http://localhost:5000/hubs/messenger",
    assetsBaseUrl: "https://host.bariserv.net/GamersCommunity",
    avatarMinId: 1,
    avatarMaxId: 12,
    groupAvatarMinId: 1,
    groupAvatarMaxId: 18,
    googleClientId: "",
};
