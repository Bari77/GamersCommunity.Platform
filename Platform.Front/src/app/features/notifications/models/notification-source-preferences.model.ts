import { NotificationKindPreferenceDto } from "../dto/notification-kind-preference.dto";
import { NotificationSourcePreferencesDto } from "../dto/notification-source-preferences.dto";

/** Notifications of one source (the platform, or a game) that a user can turn on or off. */
export class NotificationSourcePreferences {
    public constructor(
        public idGame: number | null,
        public urlValue: string | null,
        public title: string | null,
        public logoUrl: string | null,
        public isEnabled: boolean,
        public kinds: NotificationKindPreferenceDto[],
    ) {}

    public get isPlatform(): boolean {
        return this.idGame === null;
    }

    public static fromDto(dto: NotificationSourcePreferencesDto): NotificationSourcePreferences {
        return new NotificationSourcePreferences(
            dto.idGame ?? null,
            dto.urlValue ?? null,
            dto.title ?? null,
            dto.logoUrl ?? null,
            dto.isEnabled,
            dto.kinds ?? [],
        );
    }
}
