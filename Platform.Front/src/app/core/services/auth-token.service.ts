import { HttpClient } from "@angular/common/http";
import { computed, inject, Injectable, signal } from "@angular/core";
import { AccessTokenDto } from "@core/dto/access-token.dto";
import { AccountConfirmation } from "@core/models/account-confirmation.model";
import { TermsAcceptance } from "@core/models/terms-acceptance.model";
import { Session } from "@core/models/session.model";
import { GoogleSignInExtra } from "@core/models/google-sign-in-extra.model";
import { environment } from "environments/environment";
import { catchError, finalize, map, Observable, of, shareReplay, tap } from "rxjs";

/**
 * Holds the session of the visitor and gives the access token to send.
 *
 * The access token only lives in memory. The refresh token is a cookie that scripts cannot read: the Gateway
 * answers `refresh` with a new access token, or with nothing when the visitor has no session.
 */
@Injectable({ providedIn: "root" })
export class AuthTokenService {
    public readonly session = computed(() => this.$session());

    private readonly http = inject(HttpClient);

    private readonly $session = signal<Session | null>(null);
    private refresh: Observable<boolean> | null = null;
    private restored = false;

    public login(email: string, password: string): Observable<Session> {
        return this.open("login", { email, password });
    }

    public register(email: string, password: string, terms: TermsAcceptance): Observable<Session> {
        return this.open("register", { email, password, ...terms });
    }

    /**
     * The password is only needed to link Google to an account that already uses the same email, and the terms to
     * create an account.
     */
    public loginWithGoogle(credential: string, extra: GoogleSignInExtra = {}): Observable<Session> {
        return this.open("google", { credential, ...extra });
    }

    public logout(): Observable<void> {
        return this.post<null>("logout").pipe(map(() => this.$session.set(null)));
    }

    /** Deletes the account for good. A player without a password confirms with a new Google credential. */
    public deleteAccount(confirmation: AccountConfirmation): Observable<void> {
        return this.post<null>("delete", confirmation).pipe(map(() => this.$session.set(null)));
    }

    /** The bearer value to send, or null when the visitor has no usable session. */
    public bearerToken(): Observable<string | null> {
        if (!this.$session() || this.msLeft() > 0) {
            return of(this.$session()?.accessToken ?? null);
        }

        return this.sharedRefresh().pipe(map((renewed) => (renewed ? this.$session()!.accessToken : null)));
    }

    /** Opens the session kept by the cookie, before anything reads it. */
    public restoreSession(): Observable<boolean> {
        return this.sharedRefresh();
    }

    /**
     * Renews a token that is about to expire, so requests never have to wait on a refresh. Also retries a
     * restoration that the Gateway has not answered.
     */
    public refreshBeforeExpiry(skewMs: number): Observable<boolean> {
        const upToDate = this.$session() ? this.msLeft() >= skewMs : this.restored;
        return upToDate ? of(false) : this.sharedRefresh();
    }

    /** Every caller shares the same refresh. A network failure keeps the session, which may still be alive. */
    private sharedRefresh(): Observable<boolean> {
        const before = this.$session();

        this.refresh ??= this.post<AccessTokenDto | null>("refresh").pipe(
            map((token) => {
                this.restored = true;
                // The visitor may have signed in or out in the meantime.
                if (this.$session() === before) {
                    this.$session.set(token ? this.toSession(token) : null);
                }
                return !!this.$session();
            }),
            catchError(() => of(false)),
            finalize(() => (this.refresh = null)),
            shareReplay({ bufferSize: 1, refCount: false }),
        );

        return this.refresh;
    }

    private open(route: string, body: object): Observable<Session> {
        return this.post<AccessTokenDto>(route, body).pipe(
            map((token) => this.toSession(token)),
            tap((session) => this.$session.set(session)),
        );
    }

    private post<T>(route: string, body: object | null = null): Observable<T> {
        return this.http.post<T>(`${environment.apiUrl}/auth/${route}`, body, { withCredentials: true });
    }

    private toSession(token: AccessTokenDto): Session {
        return {
            accountId: token.accountId,
            accessToken: token.accessToken,
            expiresAt: Date.now() + token.expiresIn * 1000,
        };
    }

    private msLeft(): number {
        return (this.$session()?.expiresAt ?? 0) - Date.now();
    }
}
