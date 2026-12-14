import { computed, inject, Injectable, signal } from "@angular/core";
import { firstValueFrom } from "rxjs";
import { StatsDashboard } from "../models/stats-dashboard.model";
import { StatsService } from "../services/stats.service";

@Injectable()
export class StatsStore {
    public readonly dashboard = computed(() => this.$dashboard());
    public readonly loading = computed(() => this.$loading());

    private readonly service = inject(StatsService);

    private readonly $dashboard = signal<StatsDashboard | null>(null);
    private readonly $loading = signal(false);

    public async reload(): Promise<void> {
        this.$loading.set(true);
        try {
            this.$dashboard.set(await firstValueFrom(this.service.dashboard()));
        } finally {
            this.$loading.set(false);
        }
    }
}
