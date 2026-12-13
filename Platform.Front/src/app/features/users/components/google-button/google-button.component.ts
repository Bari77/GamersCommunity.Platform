import { AfterViewInit, Component, ElementRef, inject, LOCALE_ID, NgZone, output, viewChild } from "@angular/core";
import { GoogleIdentityModel } from "@features/users/models/google-identity.model";
import { environment } from "environments/environment";

const SCRIPT_URL = "https://accounts.google.com/gsi/client";

/** Button drawn by Google, the only way to get an ID token. Stays empty when the script cannot load. */
@Component({
    standalone: true,
    selector: "app-google-button",
    templateUrl: "./google-button.component.html",
    styleUrl: "./google-button.component.scss",
})
export class GoogleButtonComponent implements AfterViewInit {
    /** ID token of the player. */
    public readonly signedIn = output<string>();

    private readonly host = viewChild.required<ElementRef<HTMLElement>>("host");
    private readonly locale = inject(LOCALE_ID);
    private readonly zone = inject(NgZone);

    public ngAfterViewInit(): void {
        if (this.google()) {
            this.render();
            return;
        }

        const script = document.createElement("script");
        script.src = SCRIPT_URL;
        script.async = true;
        script.onload = (): void => this.render();
        document.head.appendChild(script);
    }

    private render(): void {
        const google = this.google();
        google?.initialize({
            client_id: environment.googleClientId,
            callback: ({ credential }) => this.zone.run(() => this.signedIn.emit(credential)),
        });
        google?.renderButton(this.host().nativeElement, {
            theme: "filled_black",
            size: "large",
            text: "continue_with",
            locale: this.locale,
        });
    }

    private google(): GoogleIdentityModel | undefined {
        return (window as { google?: { accounts?: { id?: GoogleIdentityModel } } }).google?.accounts?.id;
    }
}
