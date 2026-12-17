import { Injectable } from "@angular/core";
import { BaseService } from "@shared/services/base.service";
import { Observable } from "rxjs";
import { NotificationSourcePreferencesDto } from "../dto/notification-source-preferences.dto";
import { SetNotificationPreferenceRequest } from "../dto/set-notification-preference.request";
import { NotificationSourcePreferences } from "../models/notification-source-preferences.model";

@Injectable({ providedIn: "root" })
export class NotificationPreferencesService extends BaseService {
    public constructor() {
        super("/platform/notificationpreferences");
    }

    public list(): Observable<NotificationSourcePreferences[]> {
        return this.getAll<NotificationSourcePreferencesDto, NotificationSourcePreferences>(
            NotificationSourcePreferences,
        );
    }

    /** Saves one switch and answers with every preference, as stored. */
    public set(request: SetNotificationPreferenceRequest): Observable<NotificationSourcePreferences[]> {
        return this.postList<NotificationSourcePreferencesDto, NotificationSourcePreferences>(
            NotificationSourcePreferences,
            "actions/Set",
            request,
        );
    }
}
