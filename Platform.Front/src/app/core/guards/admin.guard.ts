import { inject } from "@angular/core";
import { CanActivateFn, Router } from "@angular/router";
import { PermissionsService } from "@core/services/permissions.service";

/** Runs under `staffGuard`, which already restored the session and its roles. */
export const adminGuard: CanActivateFn = () =>
    inject(PermissionsService).isAdmin() || inject(Router).parseUrl("/moderation/users");
