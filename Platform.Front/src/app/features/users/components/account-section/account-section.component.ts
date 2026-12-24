import { Component, inject, signal } from "@angular/core";
import { Router } from "@angular/router";
import { ShellToastrService } from "@core/services/shell-toastr.service";
import { NbButtonModule, NbDialogService, NbSpinnerModule } from "@nebular/theme";
import { finalize } from "rxjs";
import { AccountDataService } from "../../account-data.service";
import { saveJsonFile } from "../../utils/save-file.util";
import { DeleteAccountDialogComponent } from "../delete-account-dialog/delete-account-dialog.component";

/** What a player can do with their data: take it with them, or erase it. */
@Component({
    standalone: true,
    selector: "app-account-section",
    imports: [NbButtonModule, NbSpinnerModule],
    templateUrl: "./account-section.component.html",
    styleUrl: "./account-section.component.scss",
})
export class AccountSectionComponent {
    public readonly exporting = signal(false);

    private readonly accountData = inject(AccountDataService);
    private readonly dialogs = inject(NbDialogService);
    private readonly toastr = inject(ShellToastrService);
    private readonly router = inject(Router);

    public download(): void {
        if (this.exporting()) {
            return;
        }

        this.exporting.set(true);
        this.accountData
            .export()
            .pipe(finalize(() => this.exporting.set(false)))
            .subscribe((data) => {
                saveJsonFile(`gamers-community-${new Date().toISOString().slice(0, 10)}.json`, data);
                this.confirm((data as { unavailableGames?: string[] }).unavailableGames ?? []);
            });
    }

    public openDeletion(): void {
        this.dialogs
            .open(DeleteAccountDialogComponent, { closeOnBackdropClick: false })
            .onClose.subscribe((deleted: boolean | undefined) => {
                if (deleted) {
                    void this.router.navigate(["/users/deleted"], { replaceUrl: true });
                }
            });
    }

    private confirm(missing: string[]): void {
        if (missing.length > 0) {
            const games = missing.join(", ");
            this.toastr.warning(
                $localize`:@@users.account.exportPartialMsg:These games did not answer: ${games}:games:. Try again later to get their data too.`,
                $localize`:@@users.account.exportPartialTitle:Incomplete file`,
            );
            return;
        }

        this.toastr.success(
            $localize`:@@users.account.exportedMsg:The file is in your downloads.`,
            $localize`:@@users.account.exportedTitle:Data downloaded`,
        );
    }
}
