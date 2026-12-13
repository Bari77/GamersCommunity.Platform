import { Injectable } from "@angular/core";
import { BaseService } from "@shared/services/base.service";
import { Observable } from "rxjs";
import { StaffGame } from "../models/staff-game.model";

@Injectable({ providedIn: "root" })
export class StaffGamesService extends BaseService {
    public constructor() {
        super("/platform/games");
    }

    public list(): Observable<StaffGame[]> {
        return this.postList(StaffGame, "actions/StaffList");
    }

    public setDisabled(id: number, isDisabled: boolean): Observable<StaffGame> {
        return this.put(StaffGame, `${id}`, { isDisabled });
    }
}
