import { HttpErrorResponse } from "@angular/common/http";
import { TestBed } from "@angular/core/testing";
import { Router } from "@angular/router";
import { UsersStore } from "@features/users/stores/users.store";
import { NbEvaIconsModule } from "@nebular/eva-icons";
import { NbThemeModule } from "@nebular/theme";
import { of, throwError } from "rxjs";
import { LoginComponent } from "./login.component";

describe("LoginComponent", () => {
    let component: LoginComponent;
    let store: jasmine.SpyObj<UsersStore>;
    let navigate: jasmine.Spy;

    beforeEach(() => {
        store = jasmine.createSpyObj<UsersStore>("UsersStore", ["login", "signup", "loginWithGoogle"]);
        store.login.and.returnValue(of(undefined));
        store.signup.and.returnValue(of(undefined));
        navigate = jasmine.createSpy("navigate");
        TestBed.configureTestingModule({
            imports: [LoginComponent, NbThemeModule.forRoot(), NbEvaIconsModule],
            providers: [
                { provide: UsersStore, useValue: store },
                { provide: Router, useValue: { navigate } },
            ],
        });
        const fixture = TestBed.createComponent(LoginComponent);
        fixture.detectChanges();
        component = fixture.componentInstance;
    });

    function fail(status: number, code?: string): ReturnType<typeof throwError> {
        return throwError(() => new HttpErrorResponse({ status, error: code ? { Code: code } : null }));
    }

    it("signs in then goes home", () => {
        component.form.setValue({ email: "frodo@example.test", password: "secret" });
        component.submit();

        expect(store.login).toHaveBeenCalledWith("frodo@example.test", "secret");
        expect(navigate).toHaveBeenCalledWith(["/home"]);
    });

    it("does not send an incomplete form", () => {
        component.form.setValue({ email: "frodo", password: "secret" });
        component.submit();

        expect(store.login).not.toHaveBeenCalled();
    });

    it("asks for a long enough password to create an account", () => {
        component.toggleSignup();
        component.form.setValue({ email: "frodo@example.test", password: "short" });
        component.submit();
        expect(store.signup).not.toHaveBeenCalled();
        expect(component.error()).toContain("8");

        component.form.controls.password.setValue("long-enough");
        component.submit();
        expect(store.signup).toHaveBeenCalledWith("frodo@example.test", "long-enough");
    });

    it("explains a refusal", () => {
        component.form.setValue({ email: "frodo@example.test", password: "secret" });
        for (const [status, code, message] of [
            [401, "INVALID_CREDENTIALS", "Wrong"],
            [429, undefined, "Too many"],
            [500, undefined, "did not complete"],
        ] as const) {
            store.login.and.returnValue(fail(status, code) as ReturnType<UsersStore["login"]>);
            component.submit();
            expect(component.error()).toContain(message);
        }
        expect(navigate).not.toHaveBeenCalled();
    });

    it("links Google to an existing account with its password", () => {
        store.loginWithGoogle.and.returnValue(fail(409, "GOOGLE_LINK_REQUIRED") as ReturnType<UsersStore["login"]>);
        component.loginWithGoogle("google-token");
        expect(component.isLinking()).toBeTrue();
        expect(component.error()).toBeNull();

        store.loginWithGoogle.and.returnValue(of(undefined));
        component.form.controls.password.setValue("secret");
        component.submit();
        expect(store.loginWithGoogle).toHaveBeenCalledWith("google-token", "secret");
        expect(navigate).toHaveBeenCalledWith(["/home"]);
    });
});
