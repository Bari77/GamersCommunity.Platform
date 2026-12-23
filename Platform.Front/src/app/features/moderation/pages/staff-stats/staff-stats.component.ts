import { DatePipe, DecimalPipe } from "@angular/common";
import { Component, computed, inject, LOCALE_ID } from "@angular/core";
import { SkeletonComponent } from "@gamerscommunity-dev/gc-ui";
import { NbButtonModule } from "@nebular/theme";
import { DayBarsComponent, DayValue } from "../../components/day-bars/day-bars.component";
import { ModerationNavComponent } from "../../components/moderation-nav/moderation-nav.component";
import { ServiceCard } from "../../models/service-card.model";
import { GameStat, gameStatLabel } from "../../models/stats-dashboard.model";
import { StatsStore } from "../../stores/stats.store";

/**
 * Cockpit of the whole site for the people who decide: the fleet of microservices with their versions, then the
 * community, each game, moderation and social figures. Admins only.
 */
@Component({
    standalone: true,
    selector: "app-staff-stats",
    imports: [DatePipe, DecimalPipe, NbButtonModule, SkeletonComponent, DayBarsComponent, ModerationNavComponent],
    templateUrl: "./staff-stats.component.html",
    styleUrl: "./staff-stats.component.scss",
})
export class StaffStatsComponent {
    public readonly tilePlaceholders = [0, 1, 2, 3, 4, 5];
    public readonly store = inject(StatsStore);

    public readonly signups = computed<DayValue[]>(
        () => this.store.dashboard()?.days.map((d) => ({ day: d.day, value: d.signups })) ?? [],
    );
    public readonly active = computed<DayValue[]>(
        () => this.store.dashboard()?.days.map((d) => ({ day: d.day, value: d.active })) ?? [],
    );
    public readonly online = computed(() => this.store.services().filter((s) => s.online).length);

    public readonly signupsLabel = $localize`:@@moderation.stats.chart.signups:Signups per day`;
    public readonly activeLabel = $localize`:@@moderation.stats.chart.active:Active users per day`;

    private readonly locale = inject(LOCALE_ID);

    public constructor() {
        void this.store.reload();
    }

    public label(stat: GameStat): string {
        return gameStatLabel(stat, this.locale);
    }

    /** Two letters standing for a service that has no logo. */
    public glyph(service: ServiceCard): string {
        return service.title.slice(0, 2).toUpperCase();
    }

    public refresh(): void {
        void this.store.reload();
    }
}
