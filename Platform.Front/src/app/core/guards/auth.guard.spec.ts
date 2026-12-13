import { TestBed } from "@angular/core/testing";
import { Router } from "@angular/router";
import { AuthTokenService } from "@core/services/auth-token.service";
import { AuthGuard } from "./auth.guard";

describe("AuthGuard", () => {
    let navigate: jasmine.Spy;

    function setup(session: object | null): AuthGuard {
        navigate = jasmine.createSpy("navigate");
        TestBed.configureTestingModule({
            providers: [
                AuthGuard,
                { provide: AuthTokenService, useValue: { session: (): object | null => session } },
                { provide: Router, useValue: { navigate } },
            ],
        });
        return TestBed.inject(AuthGuard);
    }

    it("blocks anonymous visitors and sends them to login", () => {
        expect(setup(null).canActivate()).toBeFalse();
        expect(navigate).toHaveBeenCalledWith(["/users/login"]);
    });

    it("allows authenticated visitors", () => {
        expect(setup({}).canActivate()).toBeTrue();
        expect(navigate).not.toHaveBeenCalled();
    });
});
