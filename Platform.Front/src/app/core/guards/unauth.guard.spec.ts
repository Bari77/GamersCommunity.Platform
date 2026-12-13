import { TestBed } from "@angular/core/testing";
import { Router } from "@angular/router";
import { AuthTokenService } from "@core/services/auth-token.service";
import { UsersStore } from "@features/users/stores/users.store";
import { of, throwError } from "rxjs";
import { UnauthGuard } from "./unauth.guard";

describe("UnauthGuard", () => {
    let navigate: jasmine.Spy;
    let logout: jasmine.Spy;

    beforeEach(() => {
        navigate = jasmine.createSpy("navigate");
        logout = jasmine.createSpy("logout").and.returnValue(of(undefined));
    });

    function setup(session: object | null, loggedIn: boolean): UnauthGuard {
        TestBed.configureTestingModule({
            providers: [
                UnauthGuard,
                { provide: AuthTokenService, useValue: { session: (): object | null => session, logout } },
                {
                    provide: UsersStore,
                    useValue: {
                        ensureSession: (): Promise<void> => Promise.resolve(),
                        isLoggedIn: (): boolean => loggedIn,
                    },
                },
                { provide: Router, useValue: { navigate } },
            ],
        });
        return TestBed.inject(UnauthGuard);
    }

    it("lets anonymous visitors reach the login page", async () => {
        await expectAsync(setup(null, false).canActivate()).toBeResolvedTo(true);
        expect(navigate).not.toHaveBeenCalled();
        expect(logout).not.toHaveBeenCalled();
    });

    it("redirects an active session away from the login page", async () => {
        await expectAsync(setup({}, true).canActivate()).toBeResolvedTo(false);
        expect(navigate).toHaveBeenCalledWith(["/home"]);
    });

    it("closes a session without a profile, even when the Gateway fails", async () => {
        logout.and.returnValue(throwError(() => new Error("offline")));
        await expectAsync(setup({}, false).canActivate()).toBeResolvedTo(true);
        expect(logout).toHaveBeenCalled();
    });
});
