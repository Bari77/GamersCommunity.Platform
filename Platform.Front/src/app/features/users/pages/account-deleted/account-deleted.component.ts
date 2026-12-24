import { Component } from "@angular/core";
import { RouterLink } from "@angular/router";
import { NbButtonModule, NbCardModule } from "@nebular/theme";

/** Where a player lands once their account is gone. */
@Component({
    standalone: true,
    selector: "app-account-deleted",
    imports: [RouterLink, NbCardModule, NbButtonModule],
    templateUrl: "./account-deleted.component.html",
    styleUrl: "./account-deleted.component.scss",
})
export class AccountDeletedComponent {}
