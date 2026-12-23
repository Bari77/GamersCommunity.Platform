import { DatePipe } from "@angular/common";
import { Component, inject } from "@angular/core";
import { SkeletonComponent } from "@gamerscommunity-dev/gc-ui";
import { NbButtonModule, NbSpinnerModule } from "@nebular/theme";
import { ModerationNavComponent } from "../../components/moderation-nav/moderation-nav.component";
import { StaffGamesStore } from "../../stores/staff-games.store";

/** Games registered on the Platform, with the switch that closes one entirely. */
@Component({
    standalone: true,
    selector: "app-staff-games",
    imports: [DatePipe, NbButtonModule, NbSpinnerModule, SkeletonComponent, ModerationNavComponent],
    templateUrl: "./staff-games.component.html",
    styleUrl: "./staff-games.component.scss",
})
export class StaffGamesComponent {
    public readonly rowPlaceholders = [0, 1, 2];
    public readonly store = inject(StaffGamesStore);

    public constructor() {
        void this.store.reload();
    }
}
