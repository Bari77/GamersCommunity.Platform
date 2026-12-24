import { DatePipe } from "@angular/common";
import { Component, effect, inject } from "@angular/core";
import { Router } from "@angular/router";
import { PermissionsService } from "@core/services/permissions.service";
import { NbButtonModule, NbDialogService, NbSelectModule, NbSpinnerModule } from "@nebular/theme";
import { CONDUCT_LABELS, ConductRule, SkeletonComponent } from "@gamerscommunity-dev/gc-ui";
import { UserHandleComponent } from "@shared/components/user-handle/user-handle.component";
import { firstValueFrom } from "rxjs";
import { SanctionDialogComponent } from "../../components/sanction-dialog/sanction-dialog.component";
import { SanctionDialogResult } from "../../components/sanction-dialog/sanction-dialog-result.model";
import { ModerationNavComponent } from "../../components/moderation-nav/moderation-nav.component";
import { ModerationReport } from "../../models/moderation-report.model";
import { SanctionsService } from "../../services/sanctions.service";
import { ReportsStore } from "../../stores/reports.store";
import { ModerationReportsBadgeStore } from "../../stores/moderation-reports-badge.store";

@Component({
    standalone: true,
    selector: "app-staff-reports",
    imports: [
        DatePipe,
        NbButtonModule,
        NbSelectModule,
        NbSpinnerModule,
        SkeletonComponent,
        UserHandleComponent,
        ModerationNavComponent,
    ],
    templateUrl: "./staff-reports.component.html",
    styleUrl: "./staff-reports.component.scss",
})
export class StaffReportsComponent {
    public readonly rowPlaceholders = [0, 1, 2, 3, 4];
    public readonly store = inject(ReportsStore);
    public readonly permissions = inject(PermissionsService);

    public status = this.store.status();

    private readonly labels = inject(CONDUCT_LABELS);
    private readonly reportsBadge = inject(ModerationReportsBadgeStore);
    private readonly router = inject(Router);
    private readonly dialogs = inject(NbDialogService);
    private readonly sanctions = inject(SanctionsService);
    private lastOpenCount = -1;

    public constructor() {
        void this.store.reload();

        effect(() => {
            const count = this.reportsBadge.openCount();
            if (this.lastOpenCount < 0) {
                this.lastOpenCount = count;
                return;
            }
            if (count !== this.lastOpenCount && this.status === "open") {
                void this.store.reload();
            }
            this.lastOpenCount = count;
        });
    }

    public onStatusChange(value: string): void {
        this.status = value;
        this.store.setStatus(this.status);
        void this.store.reload();
    }

    public ruleLabel(report: ModerationReport): string | null {
        return this.labels.rules[report.rule as ConductRule] ?? null;
    }

    /** The site sends no email: the moderator answers from their own mailbox, with the text ready. */
    public answerLink(report: ModerationReport): string {
        const subject = $localize`:@@moderation.reports.answer.subject:Your report ${report.reference}:reference:`;
        const body =
            report.status === "dismissed"
                ? $localize`:@@moderation.reports.answer.dismissed:Hello, a person examined your report ${report.reference}:reference:. We did not find a breach of our rules or of the law, so the content stays online. You can contest this decision by answering this message, or go to court.`
                : $localize`:@@moderation.reports.answer.actioned:Hello, a person examined your report ${report.reference}:reference: and we acted on the content. Thank you. You can contest this decision by answering this message, or go to court.`;
        return `mailto:${report.visitorEmail}?subject=${encodeURIComponent(subject)}&body=${encodeURIComponent(body)}`;
    }

    public openUser(publicId: string): void {
        void this.router.navigate(["/moderation/users", publicId]);
    }

    /** For a page: the content is dealt with where it is, then the report is closed. */
    public async markActioned(report: ModerationReport): Promise<void> {
        await this.store.updateStatus(report.publicId, "actioned");
    }

    public async dismiss(report: ModerationReport): Promise<void> {
        await this.store.updateStatus(report.publicId, "dismissed");
    }

    public async sanction(report: ModerationReport, kind: "mute" | "ban"): Promise<void> {
        if (kind === "ban" && !this.permissions.canBan()) {
            return;
        }
        const ref = this.dialogs.open(SanctionDialogComponent, {
            context: { kind, nickname: report.targetLabel },
        });
        const result = (await firstValueFrom(ref.onClose)) as SanctionDialogResult | null;
        if (!result) {
            return;
        }
        await firstValueFrom(
            this.sanctions.create({
                targetPublicId: report.targetPublicId,
                kind,
                rule: result.rule,
                entitled: result.reason,
                endDate: result.endDate?.toISOString() ?? null,
            }),
        );
        await this.store.updateStatus(report.publicId, "actioned");
    }
}
