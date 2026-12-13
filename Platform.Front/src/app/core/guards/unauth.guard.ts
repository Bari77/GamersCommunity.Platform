import { inject, Injectable } from "@angular/core";
import { CanActivate, Router } from "@angular/router";
import { AuthTokenService } from "@core/services/auth-token.service";
import { UsersStore } from "@features/users/stores/users.store";
import { catchError, firstValueFrom, of } from "rxjs";

@Injectable()
export class UnauthGuard implements CanActivate {
    private readonly authToken = inject(AuthTokenService);
    private readonly usersStore = inject(UsersStore);
    private readonly router = inject(Router);

    public async canActivate(): Promise<boolean> {
        if (!this.authToken.session()) {
            return true;
        }

        await this.usersStore.ensureSession();
        if (this.usersStore.isLoggedIn()) {
            void this.router.navigate(["/home"]);
            return false;
        }

        // Signed in without a profile: start again.
        await firstValueFrom(this.authToken.logout().pipe(catchError(() => of(undefined))));
        return true;
    }
}
