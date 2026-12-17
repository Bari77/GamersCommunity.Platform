export interface NotificationKindPreferenceDto {
    key: string;
    /** Name by language code, from the game; absent for a platform kind. */
    label?: Record<string, string> | null;
    description?: Record<string, string> | null;
    isEnabled: boolean;
    enabledByDefault: boolean;
}
