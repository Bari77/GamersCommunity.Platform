import { HttpErrorResponse } from "@angular/common/http";
import { ComponentFixture, TestBed } from "@angular/core/testing";
import { NbDialogRef, NbThemeModule } from "@nebular/theme";
import { Observable, of, throwError } from "rxjs";
import { AccountDataService } from "../../account-data.service";
import { AccountDeletionPreview } from "../../models/account-deletion-preview.model";
import { UsersStore } from "../../stores/users.store";
import { DeleteAccountDialogComponent } from "./delete-account-dialog.component";

describe("DeleteAccountDialogComponent", () => {
    let store: jasmine.SpyObj<UsersStore>;
    let close: jasmine.Spy;

    beforeEach(() => {
        store = jasmine.createSpyObj<UsersStore>("UsersStore", ["deleteAccount"]);
        store.deleteAccount.and.returnValue(of(undefined));
        close = jasmine.createSpy("close");
    });

    function open(preview: AccountDeletionPreview): ComponentFixture<DeleteAccountDialogComponent> {
        TestBed.configureTestingModule({
            imports: [DeleteAccountDialogComponent, NbThemeModule.forRoot()],
            providers: [
                { provide: UsersStore, useValue: store },
                { provide: NbDialogRef, useValue: { close } },
                {
                    provide: AccountDataService,
                    useValue: { previewDeletion: (): Observable<AccountDeletionPreview> => of(preview) },
                },
            ],
        });
        const fixture = TestBed.createComponent(DeleteAccountDialogComponent);
        fixture.detectChanges();
        return fixture;
    }

    it("names the next leaders, the disbanded groups and the silent games", () => {
        const text = open(
            new AccountDeletionPreview(
                true,
                [
                    { game: "World of Warcraft", group: "Watchers", successor: "Thalia" },
                    { game: "League of Legends", group: "Nexus", successor: null },
                ],
                ["Another game"],
            ),
        ).nativeElement.textContent as string;

        expect(text).toMatch(/Watchers\s*\(World of Warcraft\) goes to\s*Thalia/);
        expect(text).toMatch(/Nexus\s*\(League of Legends\) is disbanded/);
        expect(text).toContain("Another game did not answer");
    });

    it("deletes only once the password is typed", () => {
        const dialog = open(new AccountDeletionPreview(true, [], [])).componentInstance;
        dialog.submit();
        expect(store.deleteAccount).not.toHaveBeenCalled();

        dialog.password.setValue("my-precious");
        dialog.submit();

        expect(store.deleteAccount).toHaveBeenCalledOnceWith({ password: "my-precious" });
        expect(close).toHaveBeenCalledOnceWith(true);
    });

    it("asks a player without a password for Google", () => {
        const dialog = open(new AccountDeletionPreview(false, [], [])).componentInstance;
        dialog.password.setValue("ignored");
        expect(dialog.confirmed()).toBeFalse();

        dialog.credential.set("google-token");
        dialog.submit();

        expect(store.deleteAccount).toHaveBeenCalledOnceWith({ credential: "google-token" });
    });

    it("stays open and explains a refusal", () => {
        store.deleteAccount.and.returnValue(
            throwError(() => new HttpErrorResponse({ status: 403, error: { Code: "INVALID_CREDENTIALS" } })),
        );
        const dialog = open(new AccountDeletionPreview(true, [], [])).componentInstance;
        dialog.password.setValue("wrong");
        dialog.submit();

        expect(dialog.error()).toBe("Wrong password.");
        expect(dialog.deleting()).toBeFalse();
        expect(close).not.toHaveBeenCalled();
    });
});
