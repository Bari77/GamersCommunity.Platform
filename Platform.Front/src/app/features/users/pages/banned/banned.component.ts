import { DatePipe } from "@angular/common";
import { Component, computed, inject, OnDestroy, signal } from "@angular/core";
import { Router, RouterLink } from "@angular/router";
import { LEGAL_CONTACT } from "@core/constants/legal.constants";
import { CONDUCT_LABELS, ConductRule, SkeletonTextComponent } from "@gamerscommunity-dev/gc-ui";
import { NbButtonModule, NbCardModule } from "@nebular/theme";
import { AccountDataService } from "../../account-data.service";
import { AccountSectionComponent } from "../../components/account-section/account-section.component";
import { Ban } from "../../models/ban.model";
import { UsersStore } from "../../stores/users.store";

/** All a banned player can open: why, how to contest, and their data. Leaving it closes the session. */
@Component({
    standalone: true,
    selector: "app-banned",
    imports: [DatePipe, RouterLink, NbButtonModule, NbCardModule, SkeletonTextComponent, AccountSectionComponent],
    templateUrl: "./banned.component.html",
    styleUrl: "./banned.component.scss",
})
export class BannedComponent implements OnDestroy {
    public readonly ban = signal<Ban | null>(null);
    public readonly ruleLabel = computed(() => this.labels.rules[this.ban()?.rule as ConductRule] ?? null);
    public readonly contestLink = computed(() => {
        const subject = $localize`:@@users.banned.contestSubject:Ban of ${this.ban()?.handle ?? ""}:handle:`;
        return `mailto:${LEGAL_CONTACT}?subject=${encodeURIComponent(subject)}`;
    });

    protected readonly contact = LEGAL_CONTACT;

    private readonly labels = inject(CONDUCT_LABELS);
    private readonly usersStore = inject(UsersStore);
    private readonly router = inject(Router);

    public constructor() {
        inject(AccountDataService)
            .getBan()
            .subscribe({
                next: (ban) => {
                    this.ban.set(ban);
                    if (!ban) {
                        void this.router.navigate(["/home"]);
                    }
                },
                // The reason was already shown.
                error: () => void this.router.navigate(["/home"]),
            });
    }

    public ngOnDestroy(): void {
        if (this.usersStore.banned()) {
            this.usersStore.closeSession();
        }
    }

    public leave(): void {
        void this.router.navigate(["/home"]);
    }
}
