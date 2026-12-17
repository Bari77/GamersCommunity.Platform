import { TestBed } from "@angular/core/testing";
import { NotificationSourcePreferences } from "@features/notifications/models/notification-source-preferences.model";
import { NotificationPreferencesService } from "@features/notifications/services/notification-preferences.service";
import { NbEvaIconsModule } from "@nebular/eva-icons";
import { NbDialogRef, NbThemeModule } from "@nebular/theme";
import { of, throwError } from "rxjs";
import { NotificationPreferencesDialogComponent } from "./notification-preferences-dialog.component";

describe("NotificationPreferencesDialogComponent", () => {
    const platform = (isEnabled: boolean): NotificationSourcePreferences =>
        NotificationSourcePreferences.fromDto({
            isEnabled,
            kinds: [{ key: "friend_request", isEnabled: true, enabledByDefault: true }],
        });
    const game = NotificationSourcePreferences.fromDto({
        idGame: 7,
        title: "World Of Warcraft",
        logoUrl: "https://wow.example/favicon.png",
        isEnabled: true,
        kinds: [
            {
                key: "guild_application",
                label: { en: "Guild applications", fr: "Candidatures de guilde" },
                isEnabled: false,
                enabledByDefault: true,
            },
        ],
    });

    let service: jasmine.SpyObj<NotificationPreferencesService>;

    async function create(): Promise<{ component: NotificationPreferencesDialogComponent; text: () => string }> {
        TestBed.configureTestingModule({
            imports: [NotificationPreferencesDialogComponent, NbThemeModule.forRoot(), NbEvaIconsModule],
            providers: [
                { provide: NotificationPreferencesService, useValue: service },
                { provide: NbDialogRef, useValue: { close: jasmine.createSpy("close") } },
            ],
        });
        const fixture = TestBed.createComponent(NotificationPreferencesDialogComponent);
        fixture.detectChanges();
        await fixture.whenStable();
        fixture.detectChanges();
        return {
            component: fixture.componentInstance,
            text: (): string => {
                fixture.detectChanges();
                return (fixture.nativeElement as HTMLElement).textContent ?? "";
            },
        };
    }

    beforeEach(() => {
        service = jasmine.createSpyObj<NotificationPreferencesService>("NotificationPreferencesService", [
            "list",
            "set",
        ]);
        service.list.and.returnValue(of([platform(true), game]));
    });

    it("lists the platform then each game with their kinds", async () => {
        const { text } = await create();

        expect(text()).toContain("Community");
        expect(text()).toContain("Friend requests");
        expect(text()).toContain("World Of Warcraft");
        expect(text()).toContain("Guild applications");
    });

    it("saves a switch and shows what the Platform stored", async () => {
        service.set.and.returnValue(of([platform(false), game]));
        const { component } = await create();

        await component.toggle(component.sources()![0], null, false);

        expect(service.set).toHaveBeenCalledWith({ idGame: null, kind: null, isEnabled: false });
        expect(component.sources()![0].isEnabled).toBeFalse();
        expect(component.saving()).toBeNull();
    });

    it("says so when the settings cannot be loaded", async () => {
        service.list.and.returnValue(throwError(() => new Error("down")));
        const { text } = await create();

        expect(text()).toContain("could not be loaded");
    });
});
