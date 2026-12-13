import { inject, Injectable } from "@angular/core";
import { CanActivate, Router } from "@angular/router";
import { AuthTokenService } from "@core/services/auth-token.service";

@Injectable()
export class AuthGuard implements CanActivate {
    private readonly authToken = inject(AuthTokenService);
    private readonly router = inject(Router);

    public canActivate(): boolean {
        if (this.authToken.session()) {
            return true;
        }

        void this.router.navigate(["/users/login"]);
        return false;
    }
}
