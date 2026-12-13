import { TestBed } from "@angular/core/testing";
import { GamesStore } from "@features/games/stores/games.store";
import { of, throwError } from "rxjs";
import { StaffGame } from "../models/staff-game.model";
import { StaffGamesService } from "../services/staff-games.service";
import { StaffGamesStore } from "./staff-games.store";

describe("StaffGamesStore", () => {
    const chess = game(1, false);
    const cards = game(2, false);
    let service: jasmine.SpyObj<StaffGamesService>;
    let gamesStore: jasmine.SpyObj<GamesStore>;
    let store: StaffGamesStore;

    beforeEach(async () => {
        service = jasmine.createSpyObj<StaffGamesService>("StaffGamesService", ["list", "setDisabled"]);
        gamesStore = jasmine.createSpyObj<GamesStore>("GamesStore", ["reload"]);
        service.list.and.returnValue(of([chess, cards]));
        TestBed.configureTestingModule({
            providers: [
                StaffGamesStore,
                { provide: StaffGamesService, useValue: service },
                { provide: GamesStore, useValue: gamesStore },
            ],
        });
        store = TestBed.inject(StaffGamesStore);
        await store.reload();
    });

    function game(id: number, isDisabled: boolean): StaffGame {
        const dto = { id, title: `Game ${id}`, urlValue: `/game-${id}`, logoUrl: "", genre: "Board", isDisabled };
        return StaffGame.fromDto({ ...dto, frontUrl: null, lastSeenAt: null });
    }

    it("disables one game and refreshes the menus", async () => {
        service.setDisabled.and.returnValue(of(game(1, true)));

        await store.setDisabled(chess, true);

        expect(service.setDisabled).toHaveBeenCalledOnceWith(1, true);
        expect(store.rows().map((row) => row.isDisabled)).toEqual([true, false]);
        expect(gamesStore.reload).toHaveBeenCalledTimes(1);
    });

    it("leaves the list as it is when the Platform refuses", async () => {
        service.setDisabled.and.returnValue(throwError(() => new Error("403")));

        await expectAsync(store.setDisabled(chess, true)).toBeRejected();

        expect(store.rows()).toEqual([chess, cards]);
        expect(store.busy()).toBeFalse();
        expect(gamesStore.reload).not.toHaveBeenCalled();
    });
});
