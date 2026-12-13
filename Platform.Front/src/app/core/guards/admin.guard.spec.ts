import { TestBed } from "@angular/core/testing";
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot } from "@angular/router";
import { PermissionsService } from "@core/services/permissions.service";
import { adminGuard } from "./admin.guard";

describe("adminGuard", () => {
    function run(isAdmin: boolean): unknown {
        TestBed.configureTestingModule({
            providers: [{ provide: PermissionsService, useValue: { isAdmin: (): boolean => isAdmin } }],
        });
        return TestBed.runInInjectionContext(() => adminGuard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot));
    }

    it("lets administrators in", () => {
        expect(run(true)).toBeTrue();
    });

    it("sends moderators back to the directory", () => {
        expect(run(false)).toEqual(TestBed.inject(Router).parseUrl("/moderation/users"));
    });
});
