import { Routes } from "@angular/router";
import { AuthGuard } from "@core/guards/auth.guard";
import { UnauthGuard } from "@core/guards/unauth.guard";

export const usersRoutes: Routes = [
    {
        path: "login",
        data: { breadcrumb: $localize`:@@core.breadcrumb.login:Sign in` },
        loadComponent: () => import("./pages/login/login.component").then((m) => m.LoginComponent),
        canActivate: [UnauthGuard],
    },
    {
        path: "logout",
        loadComponent: () => import("./pages/logout/logout.component").then((m) => m.LogoutComponent),
    },
    {
        path: "profile",
        data: { breadcrumb: $localize`:@@core.breadcrumb.profile:My profile` },
        loadComponent: () => import("./pages/profile/profile.component").then((m) => m.ProfileComponent),
        canActivate: [AuthGuard],
    },
    {
        path: "deleted",
        data: { breadcrumb: $localize`:@@core.breadcrumb.users.deleted:Account deleted` },
        loadComponent: () =>
            import("./pages/account-deleted/account-deleted.component").then((m) => m.AccountDeletedComponent),
    },
    {
        path: "banned",
        data: { breadcrumb: $localize`:@@core.breadcrumb.users.banned:Account banned` },
        loadComponent: () => import("./pages/banned/banned.component").then((m) => m.BannedComponent),
        canActivate: [AuthGuard],
    },
    {
        path: "search",
        data: { breadcrumb: $localize`:@@core.breadcrumb.users.search:Player search` },
        loadComponent: () => import("./pages/user-search/user-search.component").then((m) => m.UserSearchComponent),
    },
    {
        path: ":publicId",
        data: { breadcrumb: $localize`:@@core.breadcrumb.users.profile:Profile` },
        loadComponent: () => import("./pages/user-profile/user-profile.component").then((m) => m.UserProfileComponent),
    },
];
