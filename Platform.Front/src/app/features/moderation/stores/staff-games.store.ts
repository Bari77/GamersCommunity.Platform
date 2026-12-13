import { computed, inject, Injectable, signal } from "@angular/core";
import { GamesStore } from "@features/games/stores/games.store";
import { firstValueFrom } from "rxjs";
import { StaffGame } from "../models/staff-game.model";
import { StaffGamesService } from "../services/staff-games.service";

@Injectable()
export class StaffGamesStore {
    public readonly rows = computed(() => this.$rows());
    public readonly loading = computed(() => this.$loading());
    public readonly busy = computed(() => this.$busy());

    private readonly service = inject(StaffGamesService);
    private readonly gamesStore = inject(GamesStore);

    private readonly $rows = signal<StaffGame[]>([]);
    private readonly $loading = signal(false);
    private readonly $busy = signal(false);

    public async reload(): Promise<void> {
        this.$loading.set(true);
        try {
            this.$rows.set(await firstValueFrom(this.service.list()));
        } finally {
            this.$loading.set(false);
        }
    }

    public async setDisabled(game: StaffGame, isDisabled: boolean): Promise<void> {
        this.$busy.set(true);
        try {
            const updated = await firstValueFrom(this.service.setDisabled(game.id, isDisabled));
            this.$rows.update((rows) => rows.map((row) => (row.id === updated.id ? updated : row)));
            // The menus and the home page list open games only.
            this.gamesStore.reload();
        } finally {
            this.$busy.set(false);
        }
    }
}
