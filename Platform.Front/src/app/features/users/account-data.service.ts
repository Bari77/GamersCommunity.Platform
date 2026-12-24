import { Injectable } from "@angular/core";
import { BaseService } from "@shared/services/base.service";
import { environment } from "environments/environment";
import { map, Observable } from "rxjs";
import { AccountDeletionPreviewDto } from "./dto/account-deletion-preview.dto";
import { AccountDeletionPreview } from "./models/account-deletion-preview.model";
import { BanDto } from "./dto/ban.dto";
import { Ban } from "./models/ban.model";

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

    /** The current ban of the player, or null. */
    public getBan(): Observable<Ban | null> {
        return this.http
            .post<BanDto | null>(`${environment.apiUrl}${RESOURCE}/actions/GetBan`, {})
            .pipe(map((dto) => (dto ? Ban.fromDto(dto) : null)));
    }

    public previewDeletion(): Observable<AccountDeletionPreview> {
        return this.post<AccountDeletionPreviewDto, AccountDeletionPreview>(
            AccountDeletionPreview,
            "actions/GetDeletionPreview",
        );
    }
}
