import { Component, inject, OnInit } from "@angular/core";
import { UsersStore } from "@features/users/stores/users.store";
import { NbCardModule, NbSpinnerModule } from "@nebular/theme";

@Component({
    standalone: true,
    selector: "app-logout",
    imports: [NbCardModule, NbSpinnerModule],
    templateUrl: "./logout.component.html",
    styleUrl: "./logout.component.scss",
})
export class LogoutComponent implements OnInit {
    public readonly usersStore = inject(UsersStore);

    public ngOnInit(): void {
        this.usersStore.logout();
    }
}
