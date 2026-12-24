import {
    ApplicationConfig,
    importProvidersFrom,
    inject,
    provideAppInitializer,
    provideBrowserGlobalErrorListeners,
    provideZoneChangeDetection,
} from "@angular/core";
import { provideRouter, withComponentInputBinding } from "@angular/router";

import { provideHttpClient, withInterceptors } from "@angular/common/http";
import { provideAnimations } from "@angular/platform-browser/animations";
import { conductLabels } from "@core/constants/conduct-labels";
import { AuthGuard } from "@core/guards/auth.guard";
import { UnauthGuard } from "@core/guards/unauth.guard";
import { authTokenInterceptor } from "@core/interceptors/auth-token.interceptor";
import { errorInterceptor } from "@core/interceptors/error.interceptor";
import { successInterceptor } from "@core/interceptors/success.interceptor";
import { GameRoutesService } from "@core/federation/game-routes.service";
import { AuthTokenService } from "@core/services/auth-token.service";
import { PermissionsService } from "@core/services/permissions.service";
import { RoleService } from "@core/services/role.service";
import { ShellToastrService } from "@core/services/shell-toastr.service";
import { NbEvaIconsModule } from "@nebular/eva-icons";
import { NbRoleProvider, NbSecurityModule } from "@nebular/security";
import {
    NbButtonModule,
    NbCardModule,
    NbDialogModule,
    NbGlobalPhysicalPosition,
    NbIconModule,
    NbInputModule,
    NbLayoutModule,
    NbMenuModule,
    NbThemeModule,
    NbToastrModule,
    NbToastrService,
    NbChatModule,
    NbSelectModule,
    NbCheckboxModule,
} from "@nebular/theme";
import { GC_ENVIRONMENT } from "@gamerscommunity-dev/gc-sdk";
import { CONDUCT_LABELS } from "@gamerscommunity-dev/gc-ui";
import { environment } from "environments/environment";
import { catchError, firstValueFrom, of, timeout } from "rxjs";
import { appRoutes } from "./app.routes";
import { accessControlGlobal } from "./nebular.security";

export const appConfig: ApplicationConfig = {
    providers: [
        {
            provide: GC_ENVIRONMENT,
            useValue: {
                apiUrl: environment.apiUrl,
                assetsBaseUrl: environment.assetsBaseUrl,
            },
        },
        provideBrowserGlobalErrorListeners(),
        provideZoneChangeDetection({
            eventCoalescing: true,
        }),
        provideAnimations(),
        provideRouter(appRoutes, withComponentInputBinding()),
        provideHttpClient(withInterceptors([errorInterceptor, successInterceptor, authTokenInterceptor])),
        importProvidersFrom(
            // Nebular UI
            NbThemeModule.forRoot({ name: "cosmic" }),
            NbDialogModule.forRoot(),
            NbMenuModule.forRoot(),
            NbToastrModule.forRoot({
                duration: 5000,
                destroyByClick: true,
                position: NbGlobalPhysicalPosition.TOP_RIGHT,
            }),
            NbLayoutModule,
            NbEvaIconsModule,
            NbCardModule,
            NbButtonModule,
            NbInputModule,
            NbIconModule,
            NbChatModule,
            NbSelectModule,
            NbCheckboxModule,

            // Nebular Security — Platform shell only; game remotes own ranks/capabilities.
            NbSecurityModule.forRoot({
                accessControl: {
                    ...accessControlGlobal,
                },
            }),
        ),

        // The games inject this one too, so their own toasts are counted.
        { provide: NbToastrService, useExisting: ShellToastrService },
        { provide: CONDUCT_LABELS, useFactory: conductLabels },
        { provide: NbRoleProvider, useClass: RoleService },
        PermissionsService,
        AuthGuard,
        UnauthGuard,

        provideAppInitializer(() => inject(GameRoutesService).load()),

        // Opening the session before the first component renders keeps the header, the guards and the
        // federated games on the same one. A slow or unreachable Gateway must never hold the bootstrap:
        // the store picks up a late answer on its own.
        provideAppInitializer(() =>
            firstValueFrom(
                inject(AuthTokenService)
                    .restoreSession()
                    .pipe(
                        timeout({ first: 5_000 }),
                        catchError(() => of(false)),
                    ),
            ),
        ),
    ],
};
