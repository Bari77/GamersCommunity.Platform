import { Component, inject } from "@angular/core";
import { FormBuilder, ReactiveFormsModule, Validators } from "@angular/forms";
import { CONDUCT_LABELS, CONDUCT_RULES, ConductRule } from "@gamerscommunity-dev/gc-ui";
import {
    NbButtonModule,
    NbCardModule,
    NbCheckboxModule,
    NbDialogRef,
    NbInputModule,
    NbSelectModule,
} from "@nebular/theme";
import { SanctionDialogResult } from "./sanction-dialog-result.model";

@Component({
    standalone: true,
    selector: "app-sanction-dialog",
    templateUrl: "./sanction-dialog.component.html",
    styleUrl: "./sanction-dialog.component.scss",
    imports: [ReactiveFormsModule, NbCardModule, NbButtonModule, NbInputModule, NbSelectModule, NbCheckboxModule],
})
export class SanctionDialogComponent {
    public kind: "mute" | "ban" = "mute";
    public nickname = "";

    public readonly fb = inject(FormBuilder);
    public readonly form = this.fb.group({
        rule: ["" as ConductRule | "", [Validators.required]],
        reason: ["", [Validators.required, Validators.minLength(3), Validators.maxLength(255)]],
        duration: ["24h"],
        permanent: [false],
    });

    protected readonly labels = inject(CONDUCT_LABELS);
    protected readonly rules = CONDUCT_RULES;
    protected readonly rulePlaceholder = $localize`:@@moderation.sanction.rulePlaceholder:Pick a rule`;

    private readonly dialogRef = inject(NbDialogRef<SanctionDialogComponent>);

    public submit(): void {
        const rule = this.form.value.rule;
        if (this.form.invalid || !rule) {
            return;
        }
        const permanent = this.kind === "ban" && !!this.form.value.permanent;
        this.dialogRef.close({
            rule,
            reason: this.form.value.reason!.trim(),
            endDate: permanent ? null : this.endDateFromDuration(this.form.value.duration ?? "7d"),
        } satisfies SanctionDialogResult);
    }

    public cancel(): void {
        this.dialogRef.close(null);
    }

    private endDateFromDuration(duration: string): Date {
        const now = Date.now();
        const ms =
            duration === "1h"
                ? 3_600_000
                : duration === "24h"
                  ? 86_400_000
                  : duration === "7d"
                    ? 7 * 86_400_000
                    : 30 * 86_400_000;
        return new Date(now + ms);
    }
}
