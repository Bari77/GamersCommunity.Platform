import { DatePipe } from "@angular/common";
import { Component, computed, effect, inject, signal } from "@angular/core";
import { toSignal } from "@angular/core/rxjs-interop";
import { FormBuilder, ReactiveFormsModule, Validators } from "@angular/forms";
import { UsersStore } from "@features/users/stores/users.store";
import { CONDUCT_LABELS, CONDUCT_RULES, ConductRule } from "@gamerscommunity-dev/gc-ui";
import { NbButtonModule, NbInputModule, NbSelectModule } from "@nebular/theme";
import { finalize } from "rxjs";
import { LegalDocumentComponent } from "../../components/legal-document/legal-document.component";
import { ReportReceipt } from "../../models/report-receipt.model";
import { VisitorReportsService } from "../../services/visitor-reports.service";

/** Report form open to people without an account. */
@Component({
    standalone: true,
    selector: "app-report-content",
    imports: [DatePipe, ReactiveFormsModule, NbButtonModule, NbInputModule, NbSelectModule, LegalDocumentComponent],
    templateUrl: "./report-content.component.html",
    styleUrl: "./report-content.component.scss",
})
export class ReportContentComponent {
    public readonly receipt = signal<ReportReceipt | null>(null);
    public readonly sending = signal(false);
    public readonly sentEmail = signal(false);
    public readonly signedIn = computed(() => this.usersStore.isLoggedIn());

    public readonly form = inject(FormBuilder).nonNullable.group({
        linkUrl: ["", [Validators.required, Validators.maxLength(500), Validators.pattern(/^https?:\/\/\S+$/)]],
        rule: ["" as ConductRule | "", [Validators.required]],
        reason: ["", [Validators.required, Validators.minLength(8), Validators.maxLength(1000)]],
        name: ["", [Validators.maxLength(100)]],
        email: ["", [Validators.email, Validators.maxLength(255)]],
        goodFaith: [false, [Validators.requiredTrue]],
    });

    protected readonly labels = inject(CONDUCT_LABELS);
    protected readonly rules = CONDUCT_RULES;
    protected readonly rulePlaceholder = $localize`:@@legal.report.rulePlaceholder:Pick a reason`;

    private readonly usersStore = inject(UsersStore);
    private readonly reports = inject(VisitorReportsService);
    private readonly rule = toSignal(this.form.controls.rule.valueChanges, { initialValue: "" });

    public constructor() {
        // Name and email are not asked from a player, nor for the exploitation of a minor.
        effect(() => {
            const optional = this.signedIn() || this.rule() === "sexual";
            for (const control of [this.form.controls.name, this.form.controls.email]) {
                if (optional) {
                    control.removeValidators(Validators.required);
                } else {
                    control.addValidators(Validators.required);
                }
                control.updateValueAndValidity();
            }
        });
    }

    public invalid(name: keyof typeof this.form.controls): boolean {
        const control = this.form.controls[name];
        return control.touched && control.invalid;
    }

    public submit(): void {
        this.form.markAllAsTouched();
        const { linkUrl, rule, reason, name, email, goodFaith } = this.form.getRawValue();
        if (this.form.invalid || !rule || this.sending()) {
            return;
        }

        this.sending.set(true);
        this.reports
            .submit({
                linkUrl: linkUrl.trim(),
                rule,
                reason: reason.trim(),
                name: name.trim() || null,
                email: email.trim() || null,
                goodFaith,
            })
            .pipe(finalize(() => this.sending.set(false)))
            .subscribe({
                next: (receipt) => {
                    this.sentEmail.set(!!email.trim());
                    this.receipt.set(receipt);
                },
                // The interceptor already told the visitor; the form keeps what they wrote.
                error: () => undefined,
            });
    }

    public again(): void {
        this.form.reset();
        this.receipt.set(null);
    }
}
