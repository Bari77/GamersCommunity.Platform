import { HttpErrorResponse } from "@angular/common/http";
import { Component, computed, inject, signal } from "@angular/core";
import { toSignal } from "@angular/core/rxjs-interop";
import { FormBuilder, ReactiveFormsModule } from "@angular/forms";
import { NavigationEnd, Router, RouterLink } from "@angular/router";
import { ModalComponent } from "@gamerscommunity-dev/gc-ui";
import { NbAlertModule, NbButtonModule, NbInputModule } from "@nebular/theme";
import { filter, finalize, map } from "rxjs";
import { UsersStore } from "../../stores/users.store";
import { todayIso } from "../../utils/birth-date.util";
import { AccountSectionComponent } from "../account-section/account-section.component";

/** Stands in front of the site until the player accepts the current terms. The legal pages stay readable. */
@Component({
    standalone: true,
    selector: "app-terms-gate",
    imports: [
        ReactiveFormsModule,
        RouterLink,
        ModalComponent,
        NbAlertModule,
        NbButtonModule,
        NbInputModule,
        AccountSectionComponent,
    ],
    templateUrl: "./terms-gate.component.html",
    styleUrl: "./terms-gate.component.scss",
})
export class TermsGateComponent {
    public readonly saving = signal(false);
    public readonly refused = signal(false);
    public readonly error = signal<string | null>(null);

    public readonly form = inject(FormBuilder).nonNullable.group({ birthDate: [""] });

    protected readonly heading = $localize`:@@users.terms.title:The terms of the site have changed`;
    protected readonly today = todayIso();
    protected readonly ageRequired = computed(() => this.usersStore.user()?.ageRequired ?? false);
    protected readonly ready = computed(() => !this.ageRequired() || !!this.birthDate());
    protected readonly open = computed(() => {
        const user = this.usersStore.user();
        return !!user && (user.termsRequired || user.ageRequired) && !this.url().startsWith("/legal/");
    });

    private readonly usersStore = inject(UsersStore);
    private readonly router = inject(Router);
    private readonly birthDate = toSignal(this.form.controls.birthDate.valueChanges, { initialValue: "" });
    private readonly url = toSignal(
        this.router.events.pipe(
            filter((event) => event instanceof NavigationEnd),
            map((event) => event.urlAfterRedirects),
        ),
        { initialValue: this.router.url },
    );

    public accept(): void {
        if (!this.ready() || this.saving()) {
            return;
        }

        this.saving.set(true);
        this.error.set(null);
        this.usersStore
            .acceptTerms(this.ageRequired() ? this.birthDate() : null)
            .pipe(finalize(() => this.saving.set(false)))
            .subscribe({
                next: () => this.refused.set(false),
                error: (err: unknown) => {
                    if (err instanceof HttpErrorResponse && err.error?.Code === "UNDER_AGE") {
                        this.error.set(
                            $localize`:@@users.terms.underAge:You must be at least 15 to use an account. You can take your data and delete your account below.`,
                        );
                        this.refused.set(true);
                        return;
                    }
                    this.error.set($localize`:@@users.terms.failed:Your answer was not saved. Please try again.`);
                },
            });
    }

    public leave(): void {
        this.refused.set(false);
        this.usersStore.logout();
    }
}
