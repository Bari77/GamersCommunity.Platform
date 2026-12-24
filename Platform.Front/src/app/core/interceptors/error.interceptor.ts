import { HttpErrorResponse, HttpInterceptorFn } from "@angular/common/http";
import { inject } from "@angular/core";
import { Router } from "@angular/router";
import { NbToastrService } from "@nebular/theme";
import { environment } from "environments/environment";
import { catchError, throwError } from "rxjs";

/** Refusals of the session calls that open their own screen. */
const HANDLED_BY_SESSION = ["BANNED", "UNDER_AGE", "BIRTH_DATE_MANDATORY"];

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
    const router = inject(Router);
    const toastr = inject(NbToastrService);

    return next(req).pipe(
        catchError((error: HttpErrorResponse) => {
            // The login page explains its own refusals, and a silent refresh must stay silent.
            if (req.url.startsWith(`${environment.apiUrl}/auth/`) && !req.url.endsWith("/logout")) {
                return throwError(() => error);
            }

            const refusal = messageRefusal(error.error?.Code);
            if (refusal) {
                toastr.warning(refusal, $localize`:@@error.message.title:Message not sent`);
                return throwError(() => error);
            }

            // The profile store opens the nickname prompt or the screen of a banned player, the terms explain a refusal.
            if (
                error.error?.Code === "NICKNAME_MANDATORY" ||
                (req.url.startsWith(`${environment.apiUrl}/platform/users/actions/`) &&
                    HANDLED_BY_SESSION.includes(error.error?.Code))
            ) {
                return throwError(() => error);
            }

            let msg = $localize`:@@error.httpCode.internalErrorMsg:An error occurred while processing your request. Please try again or contact an administrator.`;
            let title = $localize`:@@error.httpCode.internalErrorTitle:Error`;

            if (error.status === 0 || error.status === 504) {
                msg = $localize`:@@error.httpCode.offlineMsg:The site is currently unavailable.`;
                title = $localize`:@@error.httpCode.offlineTitle:Network error`;
                toastr.danger(msg, title, { duration: 0 });
                router.navigate(["/offline"]);
                return throwError(() => error);
            }

            switch (error.status) {
                case 400:
                    if (error.error?.Code === "BANNED") {
                        msg = $localize`:@@error.httpCode.banned:This account is banned.`;
                        title = $localize`:@@error.httpCode.bannedTitle:Account banned`;
                        break;
                    }
                    msg = $localize`:@@error.httpCode.badRequest:Please correct the data before sending it.`;
                    title = $localize`:@@error.httpCode.badRequestTitle:Incorrect data`;
                    break;

                case 401:
                    msg = $localize`:@@error.httpCode.unauthorizedMsg:Please log in again.`;
                    title = $localize`:@@error.httpCode.unauthorizedTitle:Session expired`;
                    router.navigate(["users/login"]);
                    break;

                case 403:
                    msg = $localize`:@@error.httpCode.forbiddenMsg:You do not have the necessary authorizations.`;
                    title = $localize`:@@error.httpCode.forbiddenTitle:Access denied`;
                    break;

                case 404:
                    msg = $localize`:@@error.httpCode.notFound:The requested resource could not be found.`;
                    title = $localize`:@@error.httpCode.notFoundTitle:Not found`;
                    break;
            }

            if (error.status < 500) {
                toastr.warning(msg, title);
            } else {
                toastr.danger(msg, title);
            }

            return throwError(() => error);
        }),
    );
};

/** Why a message was refused, whatever the chat and the HTTP status. */
function messageRefusal(code: string | undefined): string | null {
    switch (code) {
        case "MESSAGE_BLOCKED_WORD":
            return $localize`:@@error.message.blockedWord:It contains a word that is not allowed here.`;
        case "MESSAGE_LINK":
            return $localize`:@@error.message.link:Links to this site are not allowed here.`;
        case "MESSAGE_REPEATED":
            return $localize`:@@error.message.repeated:You already posted it recently.`;
        case "PEER_DELETED":
            return $localize`:@@social.messenger.peerDeleted:This player deleted their account. You can no longer write to them.`;
        default:
            return null;
    }
}
