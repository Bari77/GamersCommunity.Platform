import { Injectable } from "@angular/core";
import { NbToastRef, NbToastrConfig, NbToastrService } from "@nebular/theme";

/** The toasts of the shell and its games, keeping count so an automatic one can give way to a page's own. */
@Injectable({ providedIn: "root" })
export class ShellToastrService extends NbToastrService {
    private count = 0;

    public get shownCount(): number {
        return this.count;
    }

    public override show(message: unknown, title?: unknown, userConfig?: Partial<NbToastrConfig>): NbToastRef {
        this.count++;
        return super.show(message, title, userConfig);
    }
}
