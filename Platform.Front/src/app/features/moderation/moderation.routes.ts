import { Routes } from "@angular/router";
import { adminGuard } from "@core/guards/admin.guard";
import { staffGuard } from "@core/guards/staff.guard";
import { ReportsStore } from "./stores/reports.store";
import { StaffGamesStore } from "./stores/staff-games.store";
import { StaffUserDetailStore } from "./stores/staff-user-detail.store";
import { StaffUsersStore } from "./stores/staff-users.store";
import { StatsStore } from "./stores/stats.store";

export const moderationRoutes: Routes = [
    {
        path: "",
        canActivate: [staffGuard],
        children: [
            { path: "", pathMatch: "full", redirectTo: "users" },
            {
                path: "users",
                data: { breadcrumb: $localize`:@@core.breadcrumb.moderation.users:Users` },
                providers: [StaffUsersStore],
                loadComponent: () =>
                    import("./pages/staff-users/staff-users.component").then((m) => m.StaffUsersComponent),
            },
            {
                path: "users/:publicId",
                data: { breadcrumb: $localize`:@@core.breadcrumb.moderation.user:User` },
                providers: [StaffUserDetailStore],
                loadComponent: () =>
                    import("./pages/staff-user-detail/staff-user-detail.component").then(
                        (m) => m.StaffUserDetailComponent,
                    ),
            },
            {
                path: "reports",
                data: { breadcrumb: $localize`:@@core.breadcrumb.moderation.reports:Reports` },
                providers: [ReportsStore],
                loadComponent: () =>
                    import("./pages/staff-reports/staff-reports.component").then((m) => m.StaffReportsComponent),
            },
            {
                path: "games",
                canActivate: [adminGuard],
                data: { breadcrumb: $localize`:@@core.breadcrumb.moderation.games:Games` },
                providers: [StaffGamesStore],
                loadComponent: () =>
                    import("./pages/staff-games/staff-games.component").then((m) => m.StaffGamesComponent),
            },
            {
                path: "stats",
                canActivate: [adminGuard],
                data: { breadcrumb: $localize`:@@core.breadcrumb.moderation.stats:Dashboard` },
                providers: [StatsStore],
                loadComponent: () =>
                    import("./pages/staff-stats/staff-stats.component").then((m) => m.StaffStatsComponent),
            },
        ],
    },
];
