import { NotificationKindPreferenceDto } from "./notification-kind-preference.dto";

export interface NotificationSourcePreferencesDto {
    /** Absent for the platform's own notifications. */
    idGame?: number | null;
    urlValue?: string | null;
    title?: string | null;
    logoUrl?: string | null;
    isEnabled: boolean;
    kinds?: NotificationKindPreferenceDto[] | null;
}
