import { DatePipe, DecimalPipe } from "@angular/common";
import { Component, computed, inject, LOCALE_ID } from "@angular/core";
import { SkeletonComponent } from "@bari77/gc-ui";
import { DayBarsComponent, DayValue } from "../../components/day-bars/day-bars.component";
import { ModerationNavComponent } from "../../components/moderation-nav/moderation-nav.component";
import { GameStat, gameStatLabel } from "../../models/stats-dashboard.model";
import { StatsStore } from "../../stores/stats.store";

/** Product figures for the people who decide: community, moderation, social and each game. Admins only. */
@Component({
    standalone: true,
    selector: "app-staff-stats",
    imports: [DatePipe, DecimalPipe, SkeletonComponent, DayBarsComponent, ModerationNavComponent],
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

    public readonly signupsLabel = $localize`:@@moderation.stats.chart.signups:Signups per day`;
    public readonly activeLabel = $localize`:@@moderation.stats.chart.active:Active users per day`;

    private readonly locale = inject(LOCALE_ID);

    public constructor() {
        void this.store.reload();
    }

    public label(stat: GameStat): string {
        return gameStatLabel(stat, this.locale);
    }
}
