import { Injectable } from "@angular/core";
import { BaseService } from "@shared/services/base.service";
import { Observable } from "rxjs";
import { VisitorReportRequestDto } from "../dto/visitor-report-request.dto";
import { ReportReceipt } from "../models/report-receipt.model";

@Injectable({ providedIn: "root" })
export class VisitorReportsService extends BaseService {
    public constructor() {
        super("/platform/reports");
    }

    /** Open to everyone. A signed-in player is recognized, and needs neither name nor email. */
    public submit(request: VisitorReportRequestDto): Observable<ReportReceipt> {
        return this.post(ReportReceipt, "actions/Submit", request);
    }
}
