import { computed, inject, Injectable, signal } from "@angular/core";
import { firstValueFrom } from "rxjs";
import { FrontVersions } from "../models/front-versions.model";
import { buildServiceCards } from "../models/service-card.model";
import { StatsDashboard } from "../models/stats-dashboard.model";
import { ServiceVersionsService } from "../services/service-versions.service";
import { StatsService } from "../services/stats.service";

@Injectable()
export class StatsStore {
    public readonly dashboard = computed(() => this.$dashboard());
    public readonly loading = computed(() => this.$loading());
    /** Fleet of microservices with their versions; the browser's own readings fill in once they arrive. */
    public readonly services = computed(() => {
        const dashboard = this.$dashboard();
        return dashboard ? buildServiceCards(dashboard, this.$fronts()) : [];
    });
    public readonly versionsLoading = computed(() => this.$fronts() === null);

    private readonly service = inject(StatsService);
    private readonly versions = inject(ServiceVersionsService);

    private readonly $dashboard = signal<StatsDashboard | null>(null);
    private readonly $fronts = signal<FrontVersions | null>(null);
    private readonly $loading = signal(false);

    public async reload(): Promise<void> {
        const dashboard = await this.loadDashboard();

        // Never fails: a version that cannot be read is shown as unknown.
        this.$fronts.set(null);
        this.$fronts.set(await firstValueFrom(this.versions.read(dashboard.games)));
    }

    private async loadDashboard(): Promise<StatsDashboard> {
        this.$loading.set(true);
        try {
            const dashboard = await firstValueFrom(this.service.dashboard());
            this.$dashboard.set(dashboard);
            return dashboard;
        } finally {
            this.$loading.set(false);
        }
    }
}
