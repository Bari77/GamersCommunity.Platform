import { Routes } from "@angular/router";
import { HomeContainerComponent } from "./features/home/pages/home-container/home-container.component";

/** Routes of the shell. The registered games are added at startup by `GameRoutesService`. */
export const appRoutes: Routes = [
    {
        path: "",
        redirectTo: "/home",
        pathMatch: "full",
    },
    {
        path: "home",
        component: HomeContainerComponent,
    },
    {
        path: "events",
        data: { breadcrumb: $localize`:@@core.breadcrumb.events:Events` },
        loadChildren: () => import("./features/events/events.routes").then((r) => r.eventsRoutes),
    },
    {
        path: "social",
        loadChildren: () => import("./features/social/social.routes").then((r) => r.socialRoutes),
    },
    {
        path: "users",
        loadChildren: () => import("./features/users/users.routes").then((r) => r.usersRoutes),
    },
    {
        path: "moderation",
        data: { breadcrumb: $localize`:@@core.breadcrumb.moderation.label:Moderation` },
        loadChildren: () => import("./features/moderation/moderation.routes").then((r) => r.moderationRoutes),
    },
    {
        path: "legal",
        loadChildren: () => import("./features/legal/legal.routes").then((r) => r.legalRoutes),
    },
    {
        path: "offline",
        loadComponent: () =>
            import("@core/layout/splash/components/offline/offline.component").then((m) => m.OfflineComponent),
    },
    {
        path: "**",
        redirectTo: "/home",
    },
];
