import { HttpErrorResponse } from "@angular/common/http";
import { TestBed } from "@angular/core/testing";
import { provideRouter, Router } from "@angular/router";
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
        TestBed.configureTestingModule({
            imports: [LoginComponent, NbThemeModule.forRoot(), NbEvaIconsModule],
            providers: [{ provide: UsersStore, useValue: store }, provideRouter([])],
        });
        navigate = spyOn(TestBed.inject(Router), "navigate").and.resolveTo(true);
        const fixture = TestBed.createComponent(LoginComponent);
        fixture.detectChanges();
        component = fixture.componentInstance;
    });

    function fail(status: number, code?: string): ReturnType<typeof throwError> {
        return throwError(() => new HttpErrorResponse({ status, error: code ? { Code: code } : null }));
    }

    it("signs in then goes home", () => {
        component.form.patchValue({ email: "frodo@example.test", password: "secret" });
        component.submit();

        expect(store.login).toHaveBeenCalledWith("frodo@example.test", "secret");
        expect(navigate).toHaveBeenCalledWith(["/home"]);
    });

    it("does not send an incomplete form", () => {
        component.form.patchValue({ email: "frodo", password: "secret" });
        component.submit();

        expect(store.login).not.toHaveBeenCalled();
    });

    it("asks for a long enough password to create an account", () => {
        component.toggleSignup();
        component.form.patchValue({ email: "frodo@example.test", password: "short" });
        component.submit();
        expect(store.signup).not.toHaveBeenCalled();
        expect(component.error()).toContain("8");

        component.form.controls.password.setValue("long-enough");
        component.submit();
        expect(store.signup).not.toHaveBeenCalled();
        expect(component.error()).toContain("date of birth");
    });

    it("creates an account from 15 years old, once the terms are accepted", () => {
        component.toggleSignup();
        component.form.patchValue({
            email: "frodo@example.test",
            password: "long-enough",
            birthDate: `${new Date().getFullYear() - 14}-01-01`,
            terms: true,
        });
        component.submit();
        expect(component.error()).toContain("at least 15");

        component.form.patchValue({ birthDate: "1990-01-31", terms: false });
        component.submit();
        expect(component.error()).toContain("Accept the terms");
        expect(store.signup).not.toHaveBeenCalled();

        component.form.patchValue({ terms: true });
        component.submit();
        expect(store.signup).toHaveBeenCalledWith("frodo@example.test", "long-enough", {
            birthDate: "1990-01-31",
            termsVersion: 1,
        });
    });

    it("asks a new Google player for the age and the terms, then sends the same credential", () => {
        store.loginWithGoogle.and.returnValue(fail(409, "SIGNUP_REQUIRED") as ReturnType<UsersStore["login"]>);
        component.loginWithGoogle("google-token");
        expect(component.isGoogleSignup()).toBeTrue();
        expect(component.error()).toBeNull();

        store.loginWithGoogle.and.returnValue(of(undefined));
        component.form.patchValue({ birthDate: "1990-01-31", terms: true });
        component.submit();
        expect(store.loginWithGoogle).toHaveBeenCalledWith("google-token", {
            birthDate: "1990-01-31",
            termsVersion: 1,
        });
        expect(navigate).toHaveBeenCalledWith(["/home"]);
    });

    it("explains a refusal", () => {
        component.form.patchValue({ email: "frodo@example.test", password: "secret" });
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
        expect(store.loginWithGoogle).toHaveBeenCalledWith("google-token", { password: "secret" });
        expect(navigate).toHaveBeenCalledWith(["/home"]);
    });
});
