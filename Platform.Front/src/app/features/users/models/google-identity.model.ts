/** Part of the Google Identity Services script that the sign-in button uses. */
export interface GoogleIdentityModel {
    initialize(config: { client_id: string; callback: (response: { credential: string }) => void }): void;
    renderButton(parent: HTMLElement, options: Record<string, string | number>): void;
}
