import { Component, inject, input } from "@angular/core";
import { RouterLink } from "@angular/router";
import { PermissionsService } from "@core/services/permissions.service";
import { NbButtonModule } from "@nebular/theme";
import { ModerationReportsBadgeStore } from "../../stores/moderation-reports-badge.store";

@Component({
    standalone: true,
    selector: "app-moderation-nav",
    imports: [RouterLink, NbButtonModule],
    templateUrl: "./moderation-nav.component.html",
    styleUrl: "./moderation-nav.component.scss",
})
export class ModerationNavComponent {
    public readonly active = input<"users" | "reports" | "games" | "stats">("users");
    public readonly reportsBadge = inject(ModerationReportsBadgeStore);
    public readonly permissions = inject(PermissionsService);
}
