import { TestBed } from "@angular/core/testing";
import { NbAuthService, NbAuthSimpleToken, NbAuthToken } from "@nebular/auth";
import { firstValueFrom, Observable, of } from "rxjs";
import { AuthTokenService } from "./auth-token.service";

describe("AuthTokenService", () => {
    function serviceWith(token: NbAuthToken | null): AuthTokenService {
        TestBed.configureTestingModule({
            providers: [
                { provide: NbAuthService, useValue: { getToken: (): Observable<NbAuthToken | null> => of(token) } },
            ],
        });
        return TestBed.inject(AuthTokenService);
    }

    // What Nebular returns when nothing is stored.
    for (const [name, token] of [
        ["an empty token", new NbAuthSimpleToken("", "")],
        ["no token", null],
    ] as const) {
        it(`leaves a visitor alone with ${name}`, async () => {
            const service = serviceWith(token);

            expect(await firstValueFrom(service.refreshBeforeExpiry(60_000))).toBeFalse();
            expect(await firstValueFrom(service.bearerToken())).toBeNull();
            expect(await firstValueFrom(service.restoreSession())).toBeFalse();
        });
    }
});
