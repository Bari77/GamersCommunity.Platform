import { Injectable } from "@angular/core";
import { BaseService } from "@shared/services/base.service";
import { environment } from "environments/environment";
import { Observable } from "rxjs";
import { AccountDeletionPreviewDto } from "./dto/account-deletion-preview.dto";
import { AccountDeletionPreview } from "./models/account-deletion-preview.model";

const RESOURCE = "/platform/accountdata";

@Injectable({ providedIn: "root" })
export class AccountDataService extends BaseService {
    public constructor() {
        super(RESOURCE);
    }

    /** Everything the site and the games hold about the player, ready to be saved as a file. */
    public export(): Observable<object> {
        return this.http.post<object>(`${environment.apiUrl}${RESOURCE}/actions/GetExport`, {});
    }

    public previewDeletion(): Observable<AccountDeletionPreview> {
        return this.post<AccountDeletionPreviewDto, AccountDeletionPreview>(
            AccountDeletionPreview,
            "actions/GetDeletionPreview",
        );
    }
}
