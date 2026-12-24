import { HttpErrorResponse } from "@angular/common/http";
import { Component, computed, inject, signal } from "@angular/core";
import { toSignal } from "@angular/core/rxjs-interop";
import { FormControl, ReactiveFormsModule, Validators } from "@angular/forms";
import { SkeletonComponent } from "@gamerscommunity-dev/gc-ui";
import {
    NbAlertModule,
    NbButtonModule,
    NbCardModule,
    NbDialogRef,
    NbInputModule,
    NbSpinnerModule,
} from "@nebular/theme";
import { finalize } from "rxjs";
import { AccountDataService } from "../../account-data.service";
import { AccountDeletionPreview } from "../../models/account-deletion-preview.model";
import { UsersStore } from "../../stores/users.store";
import { GoogleButtonComponent } from "../google-button/google-button.component";

/** Says what goes and what stays, then deletes the account. Closes with true once it is done. */
@Component({
    standalone: true,
    selector: "app-delete-account-dialog",
    imports: [
        ReactiveFormsModule,
        NbCardModule,
        NbButtonModule,
        NbInputModule,
        NbAlertModule,
        NbSpinnerModule,
        SkeletonComponent,
        GoogleButtonComponent,
    ],
    templateUrl: "./delete-account-dialog.component.html",
    styleUrl: "./delete-account-dialog.component.scss",
})
export class DeleteAccountDialogComponent {
    public readonly password = new FormControl("", {
        nonNullable: true,
        validators: [Validators.required, Validators.maxLength(128)],
    });
    public readonly preview = signal<AccountDeletionPreview | null>(null);
    public readonly credential = signal<string | null>(null);
    public readonly deleting = signal(false);
    public readonly error = signal<string | null>(null);
    public readonly confirmed = computed(() =>
        this.preview()?.hasPassword ? !!this.$password() && this.password.valid : !!this.credential(),
    );

    private readonly $password = toSignal(this.password.valueChanges, { initialValue: "" });
    private readonly usersStore = inject(UsersStore);
    private readonly dialogRef = inject(NbDialogRef<DeleteAccountDialogComponent>);

    public constructor() {
        inject(AccountDataService)
            .previewDeletion()
            .subscribe({
                next: (preview) => this.preview.set(preview),
                // The reason was already shown.
                error: () => this.cancel(),
            });
    }

    public cancel(): void {
        this.dialogRef.close(false);
    }

    public submit(): void {
        if (!this.confirmed() || this.deleting()) {
            return;
        }

        const credential = this.credential();
        this.deleting.set(true);
        this.error.set(null);
        this.usersStore
            .deleteAccount(credential ? { credential } : { password: this.password.value })
            .pipe(finalize(() => this.deleting.set(false)))
            .subscribe({
                next: () => this.dialogRef.close(true),
                error: (err: unknown) => {
                    this.credential.set(null);
                    this.error.set(this.messageOf(err));
                },
            });
    }

    private messageOf(err: unknown): string {
        const response = err instanceof HttpErrorResponse ? err : null;
        const code = response?.status === 429 ? "ACCOUNT_LOCKED" : response?.error?.Code;
        switch (code) {
            case "INVALID_CREDENTIALS":
                return $localize`:@@users.deletion.error.password:Wrong password.`;
            case "INVALID_GOOGLE_ACCOUNT":
                return $localize`:@@users.deletion.error.google:This is not the Google account you sign in with here.`;
            case "ACCOUNT_LOCKED":
                return $localize`:@@login.error.locked:Too many attempts. Try again in a few minutes.`;
            case "LAST_ADMIN":
                return $localize`:@@users.deletion.error.lastAdmin:You are the only administrator of the site. Name another one first.`;
            default:
                return $localize`:@@users.deletion.error.unknown:Your account was not deleted. Please try again.`;
        }
    }
}
