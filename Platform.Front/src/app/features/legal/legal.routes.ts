import { Routes } from "@angular/router";

export const legalRoutes: Routes = [
    {
        path: "notice",
        data: { breadcrumb: $localize`:@@legal.nav.notice:Legal notice` },
        loadComponent: () => import("./pages/legal-notice/legal-notice.component").then((m) => m.LegalNoticeComponent),
    },
    {
        path: "privacy",
        data: { breadcrumb: $localize`:@@legal.nav.privacy:Privacy` },
        loadComponent: () =>
            import("./pages/privacy-policy/privacy-policy.component").then((m) => m.PrivacyPolicyComponent),
    },
    {
        path: "terms",
        data: { breadcrumb: $localize`:@@legal.nav.terms:Terms` },
        loadComponent: () => import("./pages/terms-of-use/terms-of-use.component").then((m) => m.TermsOfUseComponent),
    },
    {
        path: "report",
        data: { breadcrumb: $localize`:@@legal.nav.report:Report a content` },
        loadComponent: () =>
            import("./pages/report-content/report-content.component").then((m) => m.ReportContentComponent),
    },
];
