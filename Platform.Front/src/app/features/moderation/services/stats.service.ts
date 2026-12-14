import { Injectable } from "@angular/core";
import { BaseService } from "@shared/services/base.service";
import { Observable } from "rxjs";
import { StatsDashboard } from "../models/stats-dashboard.model";

@Injectable({ providedIn: "root" })
export class StatsService extends BaseService {
    public constructor() {
        super("/platform/stats");
    }

    public dashboard(): Observable<StatsDashboard> {
        return this.post(StatsDashboard, "actions/Dashboard");
    }
}
