import { Component, ElementRef, inject, viewChild } from "@angular/core";
import { Router } from "@angular/router";
import { HomeVideoComponent } from "@core/layout/splash/components/home-video/home-video.component";
import { GamesStore } from "@features/games/stores/games.store";
import { UsersStore } from "@features/users/stores/users.store";
import { NbButtonModule } from "@nebular/theme";
import { GameTileComponent } from "@shared/components/game-tile/game-tile.component";

@Component({
    standalone: true,
    selector: "app-home-container",
    imports: [HomeVideoComponent, NbButtonModule, GameTileComponent],
    templateUrl: "./home-container.component.html",
    styleUrl: "./home-container.component.scss",
})
export class HomeContainerComponent {
    public readonly tilePlaceholders = [0, 1, 2, 3, 4, 5];
    public readonly gamesStore = inject(GamesStore);
    public readonly usersStore = inject(UsersStore);
    private readonly router = inject(Router);
    private readonly gamesSection = viewChild<ElementRef<HTMLElement>>("gamesSection");

    public go(path: string): void {
        const url = path.startsWith("/") ? path : `/${path}`;
        void this.router.navigateByUrl(url);
    }

    public scrollToGames(): void {
        this.gamesSection()?.nativeElement.scrollIntoView({ behavior: "smooth", block: "start" });
    }
}
