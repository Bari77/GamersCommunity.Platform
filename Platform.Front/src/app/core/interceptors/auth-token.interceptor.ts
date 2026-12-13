import { HttpInterceptorFn } from "@angular/common/http";
import { inject } from "@angular/core";
import { AuthTokenService } from "@core/services/auth-token.service";
import { environment } from "environments/environment";
import { switchMap } from "rxjs";

export const authTokenInterceptor: HttpInterceptorFn = (req, next) => {
    // These calls rely on the session cookie, and the refresh call itself must not recurse here.
    if (req.url.startsWith(`${environment.apiUrl}/auth/`)) {
        return next(req);
    }

    return inject(AuthTokenService)
        .bearerToken()
        .pipe(
            switchMap((bearer) =>
                // Without a session the request goes out anonymous, so the API answers 401/403 and
                // the error interceptor can offer to log in again.
                next(bearer ? req.clone({ setHeaders: { Authorization: `Bearer ${bearer}` } }) : req),
            ),
        );
};
