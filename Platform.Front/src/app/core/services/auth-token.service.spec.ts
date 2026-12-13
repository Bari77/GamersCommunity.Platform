import { provideHttpClient } from "@angular/common/http";
import { HttpTestingController, provideHttpClientTesting, TestRequest } from "@angular/common/http/testing";
import { TestBed } from "@angular/core/testing";
import { environment } from "environments/environment";
import { firstValueFrom } from "rxjs";
import { AuthTokenService } from "./auth-token.service";

describe("AuthTokenService", () => {
    const token = { accountId: "frodo", accessToken: "access-1", expiresIn: 900 };
    let service: AuthTokenService;
    let http: HttpTestingController;

    beforeEach(() => {
        jasmine
            .clock()
            .install()
            .mockDate(new Date(2026, 0, 1));
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        service = TestBed.inject(AuthTokenService);
        http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => {
        jasmine.clock().uninstall();
        http.verify();
    });

    function call(route: string): TestRequest {
        const request = http.expectOne(`${environment.apiUrl}/auth/${route}`);
        expect(request.request.withCredentials).toBeTrue();
        return request;
    }

    function signIn(): void {
        service.login("frodo@example.test", "secret").subscribe();
        call("login").flush(token);
    }

    it("has no token for a visitor", async () => {
        const restored = firstValueFrom(service.restoreSession());
        call("refresh").flush(null);

        await expectAsync(restored).toBeResolvedTo(false);
        await expectAsync(firstValueFrom(service.bearerToken())).toBeResolvedTo(null);
        await expectAsync(firstValueFrom(service.refreshBeforeExpiry(120_000))).toBeResolvedTo(false);
    });

    it("sends the token until it expires, then shares one refresh", async () => {
        signIn();
        await expectAsync(firstValueFrom(service.bearerToken())).toBeResolvedTo("access-1");

        jasmine.clock().tick(900_000);
        const tokens = Promise.all([firstValueFrom(service.bearerToken()), firstValueFrom(service.bearerToken())]);
        call("refresh").flush({ ...token, accessToken: "access-2" });

        await expectAsync(tokens).toBeResolvedTo(["access-2", "access-2"]);
    });

    it("renews ahead of the expiry only", async () => {
        signIn();
        await expectAsync(firstValueFrom(service.refreshBeforeExpiry(120_000))).toBeResolvedTo(false);

        jasmine.clock().tick(800_000);
        const renewed = firstValueFrom(service.refreshBeforeExpiry(120_000));
        call("refresh").flush({ ...token, accessToken: "access-2" });

        await expectAsync(renewed).toBeResolvedTo(true);
    });

    it("drops a session that the Gateway no longer knows", () => {
        signIn();
        jasmine.clock().tick(900_000);
        service.bearerToken().subscribe();
        call("refresh").flush(null);

        expect(service.session()).toBeNull();
    });

    it("keeps the session when the network fails", async () => {
        signIn();
        jasmine.clock().tick(900_000);
        const bearer = firstValueFrom(service.bearerToken());
        call("refresh").error(new ProgressEvent("error"));

        await expectAsync(bearer).toBeResolvedTo(null);
        expect(service.session()).not.toBeNull();
    });

    it("retries a restoration that was not answered", () => {
        service.restoreSession().subscribe();
        call("refresh").error(new ProgressEvent("error"));

        service.refreshBeforeExpiry(120_000).subscribe();
        call("refresh").flush(token);

        expect(service.session()?.accountId).toBe("frodo");
    });

    it("ignores a late refresh once the visitor has signed in", () => {
        service.restoreSession().subscribe();
        const late = call("refresh");
        signIn();
        late.flush(null);

        expect(service.session()?.accountId).toBe("frodo");
    });

    it("forgets the session at the logout", () => {
        signIn();
        service.logout().subscribe();
        call("logout").flush(null);

        expect(service.session()).toBeNull();
    });
});
