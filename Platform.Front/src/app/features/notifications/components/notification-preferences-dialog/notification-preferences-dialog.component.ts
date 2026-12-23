import { Component, inject, LOCALE_ID, OnInit, signal } from "@angular/core";
import { NotificationKindPreferenceDto } from "@features/notifications/dto/notification-kind-preference.dto";
import { NotificationSourcePreferences } from "@features/notifications/models/notification-source-preferences.model";
import { NotificationKinds } from "@features/notifications/models/notification-kinds";
import { NotificationPreferencesService } from "@features/notifications/services/notification-preferences.service";
import { pickLocalized } from "@features/notifications/utils/notification-copy.util";
import { SkeletonComponent } from "@gamerscommunity-dev/gc-ui";
import { NbButtonModule, NbCardModule, NbDialogRef, NbIconModule, NbToggleModule } from "@nebular/theme";
import { firstValueFrom } from "rxjs";

/** Lets the signed-in user choose which notifications reach the bell: by source (the platform, each game) and by kind. */
@Component({
    standalone: true,
    selector: "app-notification-preferences-dialog",
    templateUrl: "./notification-preferences-dialog.component.html",
    styleUrl: "./notification-preferences-dialog.component.scss",
    imports: [NbCardModule, NbButtonModule, NbIconModule, NbToggleModule, SkeletonComponent],
})
export class NotificationPreferencesDialogComponent implements OnInit {
    public readonly placeholders = [0, 1, 2];
    public readonly sources = signal<NotificationSourcePreferences[] | null>(null);
    public readonly failed = signal(false);
    /** Switch being saved, as `idGame|kind`: it stays disabled until the Platform answers. */
    public readonly saving = signal<string | null>(null);

    private readonly service = inject(NotificationPreferencesService);
    private readonly dialogRef = inject(NbDialogRef<NotificationPreferencesDialogComponent>);
    private readonly locale = inject(LOCALE_ID);

    public async ngOnInit(): Promise<void> {
        try {
            this.sources.set(await firstValueFrom(this.service.list()));
        } catch {
            this.failed.set(true);
        }
    }

    public sourceTitle(source: NotificationSourcePreferences): string {
        return source.isPlatform ? $localize`:@@notifications.preferences.platform:Community` : (source.title ?? "");
    }

    public kindLabel(kind: NotificationKindPreferenceDto): string {
        switch (kind.key) {
            case NotificationKinds.FriendRequest:
                return $localize`:@@notifications.preferences.friendRequest:Friend requests`;
            case NotificationKinds.FriendAccepted:
                return $localize`:@@notifications.preferences.friendAccepted:Accepted friend requests`;
            default:
                return pickLocalized(kind.label, this.locale) ?? kind.key;
        }
    }

    public kindDescription(kind: NotificationKindPreferenceDto): string | null {
        return pickLocalized(kind.description, this.locale);
    }

    public switchId(source: NotificationSourcePreferences, kind: string | null): string {
        return `${source.idGame ?? ""}|${kind ?? ""}`;
    }

    public async toggle(source: NotificationSourcePreferences, kind: string | null, isEnabled: boolean): Promise<void> {
        this.saving.set(this.switchId(source, kind));
        try {
            this.sources.set(await firstValueFrom(this.service.set({ idGame: source.idGame, kind, isEnabled })));
        } catch {
            // The interceptor already told the user; show what is really stored.
            this.sources.set(await firstValueFrom(this.service.list()).catch(() => this.sources()));
        } finally {
            this.saving.set(null);
        }
    }

    public close(): void {
        this.dialogRef.close();
    }
}
