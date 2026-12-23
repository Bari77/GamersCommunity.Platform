import { Component, inject, model } from "@angular/core";
import { FormsModule } from "@angular/forms";
import { Router } from "@angular/router";
import { GameMenuItem } from "@features/games/models/game-menu.model";
import { GamesStore } from "@features/games/stores/games.store";
import { ModerationReportsBadgeStore } from "@features/moderation/stores/moderation-reports-badge.store";
import { NotificationBellComponent } from "@features/notifications/components/notification-bell/notification-bell.component";
import { UsersStore } from "@features/users/stores/users.store";
import {
    NbButtonModule,
    NbContextMenuModule,
    NbFormFieldModule,
    NbIconModule,
    NbInputModule,
    NbMenuModule,
    NbPopoverModule,
    NbSearchModule,
    NbSearchService,
    NbSpinnerModule,
    NbToastrService,
    NbTooltipModule,
    NbUserModule,
} from "@nebular/theme";
import { AvatarComponent } from "@shared/components/avatar/avatar.component";
import { SkeletonComponent } from "@gamerscommunity-dev/gc-ui";
import { UserHandleComponent } from "@shared/components/user-handle/user-handle.component";

@Component({
    standalone: true,
    selector: "app-header",
    imports: [
        FormsModule,
        NbFormFieldModule,
        NbButtonModule,
        NbInputModule,
        NbIconModule,
        NbUserModule,
        NbSearchModule,
        NbTooltipModule,
        NbContextMenuModule,
        NbSpinnerModule,
        NbMenuModule,
        NbPopoverModule,
        AvatarComponent,
        SkeletonComponent,
        NotificationBellComponent,
        UserHandleComponent,
    ],
    templateUrl: "./header.component.html",
    styleUrl: "./header.component.scss",
})
export class HeaderComponent {
    public readonly menuGroupPlaceholders = [0, 1];
    public readonly menuItemPlaceholders = [0, 1];
    public readonly gamesStore = inject(GamesStore);
    public readonly usersStore = inject(UsersStore);
    public readonly reportsBadge = inject(ModerationReportsBadgeStore);
    public readonly searchService = inject(NbSearchService);
    public readonly router = inject(Router);
    public toastr = inject(NbToastrService);

    public readonly search = model<string>();
    public readonly copied = model<boolean>(false);
    /** Side menu that replaces the navigation buttons on small screens. */
    public readonly drawerOpen = model(false);
    protected readonly unavailableLabel = $localize`:@@games.unavailable:Temporarily unavailable`;

    public constructor() {
        this.searchService.onSearchSubmit().subscribe((data: { term: string }) => {
            const term = data.term?.trim() ?? "";
            if (!term) {
                return;
            }
            void this.router.navigate(["/users/search"], { queryParams: { q: term } });
        });
    }

    public copyToClipboard(): void {
        navigator.clipboard.writeText(this.usersStore.fullNickname());
        this.copied.set(true);
    }

    public redirect(url: string): void {
        const path = url.startsWith("/") ? url : `/${url}`;
        void this.router.navigateByUrl(path);
    }

    public openGame(popover: { hide: () => void }, item: GameMenuItem): void {
        if (!item.available) {
            return;
        }

        popover.hide();
        this.redirect(item.link);
    }
}
