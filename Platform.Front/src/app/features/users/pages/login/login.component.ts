import { HttpErrorResponse } from "@angular/common/http";
import { Component, computed, inject, signal } from "@angular/core";
import { FormBuilder, ReactiveFormsModule, Validators } from "@angular/forms";
import { Router } from "@angular/router";
import { NbAlertModule, NbButtonModule, NbCardModule, NbIconModule, NbInputModule } from "@nebular/theme";
import { environment } from "environments/environment";
import { finalize, Observable } from "rxjs";
import { GoogleButtonComponent } from "../../components/google-button/google-button.component";
import { UsersStore } from "../../stores/users.store";

const MIN_PASSWORD_LENGTH = 8;

@Component({
    standalone: true,
    selector: "app-login",
    imports: [
        ReactiveFormsModule,
        NbCardModule,
        NbButtonModule,
        NbIconModule,
        NbInputModule,
        NbAlertModule,
        GoogleButtonComponent,
    ],
    templateUrl: "./login.component.html",
    styleUrl: "./login.component.scss",
})
export class LoginComponent {
    public readonly googleEnabled = !!environment.googleClientId;
    public readonly isSignup = computed(() => this.$isSignup());
    /** The email of the Google account is already used here: its password is needed once. */
    public readonly isLinking = computed(() => !!this.$googleCredential());
    public readonly loading = computed(() => this.$loading());
    public readonly error = computed(() => this.$error());

    public readonly form = inject(FormBuilder).nonNullable.group({
        email: ["", [Validators.required, Validators.email, Validators.maxLength(255)]],
        password: ["", [Validators.required, Validators.maxLength(128)]],
    });

    private readonly usersStore = inject(UsersStore);
    private readonly router = inject(Router);

    private readonly $isSignup = signal(false);
    private readonly $googleCredential = signal<string | null>(null);
    private readonly $loading = signal(false);
    private readonly $error = signal<string | null>(null);

    public toggleSignup(): void {
        this.$isSignup.update((value) => !value);
        this.$error.set(null);
    }

    public cancelLinking(): void {
        this.$googleCredential.set(null);
        this.$error.set(null);
        this.form.reset();
        this.form.controls.email.enable();
    }

    public submit(): void {
        this.form.markAllAsTouched();
        if (this.form.invalid || this.loading()) {
            return;
        }

        const { email, password } = this.form.getRawValue();
        const credential = this.$googleCredential();
        if (credential) {
            this.run(this.usersStore.loginWithGoogle(credential, password));
        } else if (!this.isSignup()) {
            this.run(this.usersStore.login(email, password));
        } else if (password.length < MIN_PASSWORD_LENGTH) {
            this.$error.set(this.messageOf("INVALID_PASSWORD"));
        } else {
            this.run(this.usersStore.signup(email, password));
        }
    }

    public loginWithGoogle(credential: string): void {
        this.run(this.usersStore.loginWithGoogle(credential), () => {
            this.$googleCredential.set(credential);
            this.form.reset();
            this.form.controls.email.disable();
        });
    }

    private run(request: Observable<void>, onLinkRequired?: () => void): void {
        this.$loading.set(true);
        this.$error.set(null);
        request.pipe(finalize(() => this.$loading.set(false))).subscribe({
            next: () => void this.router.navigate(["/home"]),
            error: (err: unknown) => {
                const code = this.codeOf(err);
                if (code === "GOOGLE_LINK_REQUIRED" && onLinkRequired) {
                    onLinkRequired();
                    return;
                }
                this.$error.set(this.messageOf(code));
            },
        });
    }

    private codeOf(err: unknown): string {
        if (!(err instanceof HttpErrorResponse)) {
            return "";
        }
        return err.status === 429 ? "ACCOUNT_LOCKED" : (err.error?.Code ?? "");
    }

    private messageOf(code: string): string {
        switch (code) {
            case "INVALID_CREDENTIALS":
                return $localize`:@@login.error.credentials:Wrong email or password.`;
            case "ACCOUNT_LOCKED":
                return $localize`:@@login.error.locked:Too many attempts. Try again in a few minutes.`;
            case "EMAIL_TAKEN":
                return $localize`:@@login.error.emailTaken:An account already uses this email.`;
            case "EMAIL_BANNED":
                return $localize`:@@login.error.emailBanned:This email belongs to a banned player.`;
            case "INVALID_EMAIL":
                return $localize`:@@login.error.email:This email is not valid.`;
            case "INVALID_PASSWORD":
                return $localize`:@@login.error.password:The password must have at least 8 characters.`;
            case "INVALID_GOOGLE_ACCOUNT":
                return $localize`:@@login.error.google:Google did not confirm this account. Please try again.`;
            default:
                return $localize`:@@login.error.unknown:The sign-in did not complete. Please try again.`;
        }
    }
}
