import { DatePipe } from "@angular/common";
import { Component, inject, OnInit } from "@angular/core";
import { RouterLink } from "@angular/router";
import { LEGAL_CONTACT } from "@core/constants/legal.constants";
import { NotificationKinds } from "@features/notifications/models/notification-kinds";
import { AppNotification } from "@features/notifications/models/notification.model";
import {
    localizeNotificationBody,
    localizeNotificationTitle,
    NotificationPayload,
    parseNotificationPayload,
} from "@features/notifications/utils/notification-copy.util";
import { CONDUCT_LABELS, ConductRule } from "@gamerscommunity-dev/gc-ui";
import { NbButtonModule, NbCardModule, NbDialogRef } from "@nebular/theme";

/** A moderation decision in full: the facts, the rule, the explanation and how to contest it. */
@Component({
    standalone: true,
    selector: "app-decision-dialog",
    imports: [DatePipe, RouterLink, NbButtonModule, NbCardModule],
    templateUrl: "./decision-dialog.component.html",
    styleUrl: "./decision-dialog.component.scss",
})
export class DecisionDialogComponent implements OnInit {
    /** Set by the dialog service. */
    public item!: AppNotification;

    protected title = "";
    protected body: string | null = null;
    protected payload: NotificationPayload = {};
    protected rule: string | null = null;
    protected explanation: string | null = null;
    protected reference: string | null = null;
    protected contestable = false;
    protected readonly contact = LEGAL_CONTACT;

    private readonly labels = inject(CONDUCT_LABELS);
    private readonly dialogRef = inject(NbDialogRef<DecisionDialogComponent>);

    public static handles(item: AppNotification): boolean {
        return (
            item.idGame === null &&
            (
                [NotificationKinds.Sanction, NotificationKinds.Report, NotificationKinds.ContentRemoved] as string[]
            ).includes(item.kind)
        );
    }

    public ngOnInit(): void {
        this.payload = parseNotificationPayload(this.item.payloadJson);
        this.title = localizeNotificationTitle(this.item);
        this.rule = this.labels.rules[this.payload.rule as ConductRule] ?? null;
        this.explanation = this.payload.explanation ?? this.payload.entitled ?? null;
        // The explanation has its own line.
        this.body = this.explanation ? null : localizeNotificationBody(this.item);
        this.reference = this.payload.reportPublicId?.slice(0, 8).toUpperCase() ?? null;
        this.contestable = this.item.title !== "notifications.report.received.title";
    }

    public close(): void {
        this.dialogRef.close();
    }
}
