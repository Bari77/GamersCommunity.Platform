import { DOCUMENT } from "@angular/common";
import { ChangeDetectionStrategy, Component, DestroyRef, effect, inject, model } from "@angular/core";
import { NavigationStart, Router, RouterLink, RouterLinkActive } from "@angular/router";
import { SkeletonComponent } from "@gamerscommunity-dev/gc-ui";
import { GameMenuItem } from "@features/games/models/game-menu.model";
import { GamesStore } from "@features/games/stores/games.store";
import { ModerationReportsBadgeStore } from "@features/moderation/stores/moderation-reports-badge.store";
import { UsersStore } from "@features/users/stores/users.store";
import { NbIconModule } from "@nebular/theme";
import { UserHandleComponent } from "@shared/components/user-handle/user-handle.component";

/**
 * Side panel holding the whole site navigation on small screens, where the header only keeps room
 * for the burger, the logo and the player's own controls.
 */
@Component({
    standalone: true,
    selector: "app-nav-drawer",
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [RouterLink, RouterLinkActive, NbIconModule, SkeletonComponent, UserHandleComponent],
    templateUrl: "./nav-drawer.component.html",
    styleUrl: "./nav-drawer.component.scss",
    host: {
        "(document:keydown.escape)": "close()",
    },
})
export class NavDrawerComponent {
    public readonly open = model(false);

    protected readonly gamesStore = inject(GamesStore);
    protected readonly usersStore = inject(UsersStore);
    protected readonly reportsBadge = inject(ModerationReportsBadgeStore);
    protected readonly placeholders = [0, 1, 2];
    protected readonly menuLabel = $localize`:@@core.header.drawer.label:Site menu`;
    protected readonly closeLabel = $localize`:@@core.header.drawer.close:Close the menu`;
    protected readonly unavailableLabel = $localize`:@@games.unavailable:Temporarily unavailable`;

    private readonly router = inject(Router);

    public constructor() {
        const body = inject(DOCUMENT).body;
        // The page under the panel must not scroll along with it on a phone.
        effect(() => body.classList.toggle("gc-scroll-locked", this.open()));

        const subscription = this.router.events.subscribe((event) => {
            if (event instanceof NavigationStart) {
                this.close();
            }
        });
        inject(DestroyRef).onDestroy(() => {
            subscription.unsubscribe();
            body.classList.remove("gc-scroll-locked");
        });
    }

    public close(): void {
        this.open.set(false);
    }

    protected openGame(item: GameMenuItem): void {
        if (!item.available) {
            return;
        }

        void this.router.navigateByUrl(item.link.startsWith("/") ? item.link : `/${item.link}`);
    }
}
