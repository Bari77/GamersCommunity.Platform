import { HttpInterceptorFn, HttpResponse } from "@angular/common/http";
import { inject } from "@angular/core";
import { ShellToastrService } from "@core/services/shell-toastr.service";
import { environment } from "environments/environment";
import { tap } from "rxjs";
import { SuccessKind, successKindOf } from "./success-kind.util";

/** Confirms every change the Gateway accepted, for the shell and the games it hosts. */
export const successInterceptor: HttpInterceptorFn = (req, next) => {
    const kind = req.url.startsWith(`${environment.apiUrl}/`)
        ? successKindOf(req.method, req.url.slice(environment.apiUrl.length))
        : null;
    if (!kind) {
        return next(req);
    }

    const toastr = inject(ShellToastrService);
    return next(req).pipe(
        tap((event) => {
            // Some RPC answer false when nothing was changed.
            if (!(event instanceof HttpResponse) || event.body === false) {
                return;
            }

            // The page reacts first: when it shows a more precise toast, this one is not needed.
            const shownBefore = toastr.shownCount;
            setTimeout(() => {
                if (toastr.shownCount === shownBefore) {
                    const { message, title } = successCopy(kind);
                    toastr.success(message, title);
                }
            });
        }),
    );
};

function successCopy(kind: SuccessKind): { message: string; title: string } {
    switch (kind) {
        case "created":
            return {
                message: $localize`:@@core.success.createdMsg:Your addition has been saved.`,
                title: $localize`:@@core.success.createdTitle:Added`,
            };
        case "saved":
            return {
                message: $localize`:@@core.success.savedMsg:Your changes have been saved.`,
                title: $localize`:@@core.success.savedTitle:Changes saved`,
            };
        case "deleted":
            return {
                message: $localize`:@@core.success.deletedMsg:The deletion went through.`,
                title: $localize`:@@core.success.deletedTitle:Deleted`,
            };
        case "done":
            return {
                message: $localize`:@@core.success.doneMsg:Your action went through.`,
                title: $localize`:@@core.success.doneTitle:Done`,
            };
    }
}
