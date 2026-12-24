import { DatePipe } from "@angular/common";
import { Component, computed, inject } from "@angular/core";
import { LEGAL_CONTACT } from "@core/constants/legal.constants";
import { CONDUCT_LABELS, ConductRule } from "@gamerscommunity-dev/gc-ui";
import { UsersStore } from "@features/users/stores/users.store";

@Component({
    standalone: true,
    selector: "app-mute-banner",
    imports: [DatePipe],
    templateUrl: "./mute-banner.component.html",
    styleUrl: "./mute-banner.component.scss",
})
export class MuteBannerComponent {
    public readonly mute = computed(() => this.usersStore.activeMute());

    public readonly rule = computed(() => this.labels.rules[this.mute()?.rule as ConductRule] ?? null);

    protected readonly contestLink = `mailto:${LEGAL_CONTACT}`;

    private readonly labels = inject(CONDUCT_LABELS);
    private readonly usersStore = inject(UsersStore);
}
