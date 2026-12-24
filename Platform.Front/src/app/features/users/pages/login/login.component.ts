import { HttpErrorResponse } from "@angular/common/http";
import { Component, computed, inject, signal } from "@angular/core";
import { FormBuilder, ReactiveFormsModule, Validators } from "@angular/forms";
import { Router, RouterLink } from "@angular/router";
import { LEGAL_VERSION, MINIMUM_AGE } from "@core/constants/legal.constants";
import { TermsAcceptance } from "@core/models/terms-acceptance.model";
import { NbAlertModule, NbButtonModule, NbCardModule, NbIconModule, NbInputModule } from "@nebular/theme";
import { environment } from "environments/environment";
import { finalize, Observable } from "rxjs";
import { GoogleButtonComponent } from "../../components/google-button/google-button.component";
import { UsersStore } from "../../stores/users.store";
import { hasReachedAge, todayIso } from "../../utils/birth-date.util";

const MIN_PASSWORD_LENGTH = 8;

@Component({
    standalone: true,
    selector: "app-login",
    imports: [
        ReactiveFormsModule,
        RouterLink,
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
    public readonly isLinking = computed(() => this.$google()?.missing === "password");
    /** Google confirmed a new player: the birth date and the terms are still needed. */
    public readonly isGoogleSignup = computed(() => this.$google()?.missing === "terms");
    public readonly loading = computed(() => this.$loading());
    public readonly error = computed(() => this.$error());

    public readonly form = inject(FormBuilder).nonNullable.group({
        email: ["", [Validators.required, Validators.email, Validators.maxLength(255)]],
        password: ["", [Validators.required, Validators.maxLength(128)]],
        birthDate: [""],
        terms: [false],
    });

    protected readonly today = todayIso();

    private readonly usersStore = inject(UsersStore);
    private readonly router = inject(Router);

    private readonly $isSignup = signal(false);
    private readonly $google = signal<{ credential: string; missing: "password" | "terms" } | null>(null);
    private readonly $loading = signal(false);
    private readonly $error = signal<string | null>(null);

    public toggleSignup(): void {
        this.$isSignup.update((value) => !value);
        this.$error.set(null);
    }

    public cancelGoogle(): void {
        this.$google.set(null);
        this.$error.set(null);
        this.form.reset();
        this.form.controls.email.enable();
        this.form.controls.password.enable();
    }

    public submit(): void {
        this.form.markAllAsTouched();
        if (this.form.invalid || this.loading()) {
            return;
        }

        const { email, password } = this.form.getRawValue();
        const google = this.$google();
        if (google?.missing === "password") {
            this.run(this.usersStore.loginWithGoogle(google.credential, { password }));
            return;
        }
        if (!google && !this.isSignup()) {
            this.run(this.usersStore.login(email, password));
            return;
        }
        if (!google && password.length < MIN_PASSWORD_LENGTH) {
            this.$error.set(this.messageOf("INVALID_PASSWORD"));
            return;
        }

        const terms = this.acceptedTerms();
        if (terms) {
            this.run(
                google
                    ? this.usersStore.loginWithGoogle(google.credential, terms)
                    : this.usersStore.signup(email, password, terms),
            );
        }
    }

    public loginWithGoogle(credential: string): void {
        this.run(this.usersStore.loginWithGoogle(credential), (missing) => {
            this.$google.set({ credential, missing });
            this.form.reset();
            this.form.controls.email.disable();
            if (missing === "terms") {
                this.form.controls.password.disable();
            }
        });
    }

    /** What the form says about the age and the terms, or null once the visitor is told what is missing. */
    private acceptedTerms(): TermsAcceptance | null {
        const { birthDate, terms } = this.form.getRawValue();
        const refusal = !birthDate
            ? "BIRTH_DATE_MANDATORY"
            : !hasReachedAge(birthDate, MINIMUM_AGE)
              ? "UNDER_AGE"
              : !terms
                ? "TERMS_REQUIRED"
                : null;
        if (refusal) {
            this.$error.set(this.messageOf(refusal));
            return null;
        }
        return { birthDate, termsVersion: LEGAL_VERSION };
    }

    private run(request: Observable<void>, onGoogle?: (missing: "password" | "terms") => void): void {
        this.$loading.set(true);
        this.$error.set(null);
        request.pipe(finalize(() => this.$loading.set(false))).subscribe({
            next: () => void this.router.navigate(["/home"]),
            error: (err: unknown) => {
                const code = this.codeOf(err);
                if (code === "GOOGLE_LINK_REQUIRED" && onGoogle) {
                    onGoogle("password");
                    return;
                }
                if (code === "SIGNUP_REQUIRED" && onGoogle) {
                    onGoogle("terms");
                    return;
                }
                // The store opened the screen of the ban.
                if (code === "BANNED") {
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
            case "BIRTH_DATE_MANDATORY":
                return $localize`:@@login.error.birthDate:Give your date of birth.`;
            case "UNDER_AGE":
                return $localize`:@@login.error.underAge:You must be at least 15 to create an account. The account is not created and nothing is saved.`;
            case "TERMS_REQUIRED":
                return $localize`:@@login.error.terms:Accept the terms of use to create your account.`;
            case "INVALID_GOOGLE_ACCOUNT":
                return $localize`:@@login.error.google:Google did not confirm this account. Please try again.`;
            default:
                return $localize`:@@login.error.unknown:The sign-in did not complete. Please try again.`;
        }
    }
}
