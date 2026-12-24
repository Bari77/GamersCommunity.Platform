import { computed, effect, inject, Injectable, signal, untracked } from "@angular/core";
import { Router } from "@angular/router";
import { AccountConfirmation } from "@core/models/account-confirmation.model";
import { GoogleSignInExtra } from "@core/models/google-sign-in-extra.model";
import { Session } from "@core/models/session.model";
import { TermsAcceptance } from "@core/models/terms-acceptance.model";
import { LEGAL_VERSION } from "@core/constants/legal.constants";
import { AuthTokenService } from "@core/services/auth-token.service";
import { PermissionsService } from "@core/services/permissions.service";
import { NbDialogService, NbMenuItem } from "@nebular/theme";
import { environment } from "environments/environment";
import {
    catchError,
    EMPTY,
    finalize,
    firstValueFrom,
    map,
    Observable,
    shareReplay,
    Subscriber,
    switchMap,
    tap,
    throwError,
} from "rxjs";
import { NicknameDialogComponent } from "../components/nickname-dialog/nickname-dialog.component";
import { LoadRequestDto } from "../dto/load.dto";
import { UpdateUserRequestDto } from "../dto/update-user.dto";
import { User } from "../models/user.model";
import { UsersService } from "../users.service";

@Injectable({ providedIn: "root" })
export class UsersStore {
    public readonly loading = computed(() => this.$loading());
    public readonly sessionResolved = computed(() => this.$sessionResolved());
    public readonly user = computed(() => this.$user());
    public readonly isLoggedIn = computed(() => !!this.$user());
    public readonly discriminator = computed(() => `#${this.$user()?.discriminator}`);
    public readonly fullNickname = computed(() => `${this.$user()?.nickname}#${this.$user()?.discriminator}`);
    public readonly menuItems = computed(() => this.getMenuItems());
    public readonly isStaff = computed(() => this.permissionsService.isStaff());
    /** The session is open, only to show the ban and let the player take or erase their data. */
    public readonly banned = computed(() => this.$banned());
    public readonly activeMute = computed(() => this.$user()?.activeMute ?? null);

    private readonly authToken = inject(AuthTokenService);
    private readonly usersService = inject(UsersService);
    private readonly dialogService = inject(NbDialogService);
    private readonly permissionsService = inject(PermissionsService);
    private readonly router = inject(Router);

    private readonly $loading = signal<boolean>(false);
    private readonly $user = signal<User | null>(null);
    private readonly $banned = signal(false);
    private readonly $sessionResolved = signal(false);
    private nicknameDialogRef: ReturnType<NbDialogService["open"]> | null = null;
    private pendingLoad: { accountId: string; request: Observable<void> } | null = null;

    public constructor() {
        // A session opened or lost later (late restoration, another tab) must update the header too.
        effect(() => {
            const session = this.authToken.session();
            untracked(() => this.syncUser(session));
        });
    }

    public async ensureSession(): Promise<void> {
        const start = Date.now();
        while (!this.$sessionResolved()) {
            if (Date.now() - start > 15_000) {
                return;
            }
            await new Promise((resolve) => setTimeout(resolve, 50));
        }
    }

    public applyTouchSession(refreshed: User): void {
        const current = this.$user();
        if (!current || current.publicId !== refreshed.publicId) {
            return;
        }

        if (
            !this.rolesEqual(current.siteRoles, refreshed.siteRoles) ||
            !this.gameRolesEqual(current.gameRoles, refreshed.gameRoles) ||
            !this.activeMuteEqual(current.activeMute, refreshed.activeMute) ||
            current.termsRequired !== refreshed.termsRequired ||
            current.ageRequired !== refreshed.ageRequired
        ) {
            this.setSession(
                new User(
                    current.id,
                    current.publicId,
                    current.nickname,
                    current.discriminator,
                    current.avatarUrl,
                    current.mail,
                    refreshed.lastConnection,
                    current.idKeycloak,
                    refreshed.siteRoles,
                    refreshed.gameRoles,
                    refreshed.activeMute,
                    refreshed.termsRequired,
                    refreshed.ageRequired,
                ),
            );
            return;
        }

        if (current.lastConnection.getTime() !== refreshed.lastConnection.getTime()) {
            this.$user.set(
                new User(
                    current.id,
                    current.publicId,
                    current.nickname,
                    current.discriminator,
                    current.avatarUrl,
                    current.mail,
                    refreshed.lastConnection,
                    current.idKeycloak,
                    current.siteRoles,
                    current.gameRoles,
                    current.activeMute,
                    current.termsRequired,
                    current.ageRequired,
                ),
            );
        }
    }

    public closeSession(): void {
        this.$banned.set(false);
        this.setSession(null);
        this.authToken
            .logout()
            .pipe(catchError(() => EMPTY))
            .subscribe();
    }

    public async refreshSessionFromTouch(): Promise<void> {
        if (!this.isLoggedIn()) {
            return;
        }

        try {
            const refreshed = await firstValueFrom(this.usersService.touch());
            this.applyTouchSession(refreshed);
        } catch (err: unknown) {
            const code = (err as { error?: { Code?: string } })?.error?.Code;
            if (code === "BANNED") {
                this.enterBan();
            }
        }
    }

    public login(email: string, password: string): Observable<void> {
        return this.signIn(this.authToken.login(email, password));
    }

    public signup(email: string, password: string, terms: TermsAcceptance): Observable<void> {
        return this.signIn(this.authToken.register(email, password, terms));
    }

    public loginWithGoogle(credential: string, extra?: GoogleSignInExtra): Observable<void> {
        return this.signIn(this.authToken.loginWithGoogle(credential, extra));
    }

    /** Accepts the terms shown on screen, with the birth date when the age was never confirmed. */
    public acceptTerms(birthDate: string | null): Observable<void> {
        return this.usersService.acceptTerms(LEGAL_VERSION, birthDate).pipe(map((user) => this.setSession(user)));
    }

    public logout(): void {
        this.$loading.set(true);
        this.authToken
            .logout()
            .pipe(
                catchError(() => EMPTY),
                finalize(() => {
                    this.$loading.set(false);
                    void this.router.navigate(["/home"]);
                }),
            )
            .subscribe(() => this.setSession(null));
    }

    public deleteAccount(confirmation: AccountConfirmation): Observable<void> {
        return this.authToken.deleteAccount(confirmation).pipe(
            tap(() => {
                this.$banned.set(false);
                this.setSession(null);
            }),
        );
    }

    public updateUser(data: UpdateUserRequestDto): Observable<User> {
        const publicId = this.$user()?.publicId;
        if (!publicId) {
            return throwError(() => new Error("User not loaded"));
        }

        this.$loading.set(true);
        return this.usersService.update(publicId, data).pipe(
            finalize(() => this.$loading.set(false)),
            map((user) => {
                this.setSession(user);
                return user;
            }),
        );
    }

    public avatarUrlForId(avatarId: number): string {
        return `${environment.assetsBaseUrl}/Avatars/${avatarId}.png`;
    }

    public groupAvatarUrlForId(avatarId: number): string {
        return `${environment.assetsBaseUrl}/Avatars/g${avatarId}.png`;
    }

    public listAvatarIds(): number[] {
        const ids: number[] = [];
        for (let id = environment.avatarMinId; id <= environment.avatarMaxId; id++) {
            ids.push(id);
        }
        return ids;
    }

    public listGroupAvatarIds(): number[] {
        const ids: number[] = [];
        for (let id = environment.groupAvatarMinId; id <= environment.groupAvatarMaxId; id++) {
            ids.push(id);
        }
        return ids;
    }

    /** Opens a session then its profile. Without a profile (nickname refused), the session is closed. */
    private signIn(request: Observable<Session>): Observable<void> {
        return request.pipe(
            switchMap((session) =>
                this.loadProfile(session.accountId).pipe(
                    catchError((err: unknown) => {
                        if (!this.$banned()) {
                            this.closeSession();
                        }
                        return throwError(() => err);
                    }),
                ),
            ),
        );
    }

    /**
     * Loads the profile of an account, sharing an in-flight load: the sign-in and the session effect both
     * ask for it, and the nickname prompt must only be opened once.
     */
    private loadProfile(accountId: string): Observable<void> {
        if (this.pendingLoad?.accountId === accountId) {
            return this.pendingLoad.request;
        }

        const request = this.requestUserLoad().pipe(
            finalize(() => {
                if (this.pendingLoad?.accountId === accountId) {
                    this.pendingLoad = null;
                }
            }),
            shareReplay({ bufferSize: 1, refCount: false }),
        );
        this.pendingLoad = { accountId, request };
        return request;
    }

    private requestUserLoad(): Observable<void> {
        return new Observable<void>((sub: Subscriber<void>) => {
            const data: LoadRequestDto = {};

            this.$loading.set(true);
            this.usersService
                .loadUser(data)
                .pipe(finalize(() => this.$loading.set(false)))
                .subscribe({
                    next: (user) => {
                        this.setSession(user);
                        sub.next();
                        sub.complete();
                    },
                    error: async (err) => {
                        if (err.error?.Code === "BANNED") {
                            this.enterBan();
                            sub.error(err);
                            sub.complete();
                            return;
                        }
                        if (err.error?.Code !== "NICKNAME_MANDATORY") {
                            sub.error(err);
                            sub.complete();
                            return;
                        }

                        data.nickname = await firstValueFrom(this.promptForNickname());

                        if (!data.nickname) {
                            sub.error(new Error("Nickname required"));
                            sub.complete();
                            return;
                        }

                        this.$loading.set(true);
                        this.usersService
                            .loadUser(data)
                            .pipe(finalize(() => this.$loading.set(false)))
                            .subscribe({
                                next: (user) => {
                                    this.setSession(user);
                                    sub.next();
                                    sub.complete();
                                },
                                error: (signupErr) => {
                                    console.error("Signup failed:", signupErr);
                                    sub.error(signupErr);
                                    sub.complete();
                                },
                            });
                    },
                });
        });
    }

    private promptForNickname(): Observable<string | undefined> {
        if (this.nicknameDialogRef) {
            return this.nicknameDialogRef.onClose as Observable<string | undefined>;
        }

        this.nicknameDialogRef = this.dialogService.open(NicknameDialogComponent, {
            closeOnBackdropClick: false,
            closeOnEsc: false,
        });

        return (this.nicknameDialogRef.onClose as Observable<string | undefined>).pipe(
            finalize(() => {
                this.nicknameDialogRef = null;
            }),
        );
    }

    /** Keeps the session, which still gives access to the ban and to the data of the player. */
    private enterBan(): void {
        this.setSession(null);
        this.$banned.set(true);
        void this.router.navigate(["/users/banned"]);
    }

    private syncUser(session: Session | null): void {
        if (session && this.$banned()) {
            return;
        }

        // The same account with a fresher token keeps its profile.
        if (session && this.$user()?.idKeycloak !== session.accountId) {
            this.loadProfile(session.accountId).subscribe({
                next: () => this.$sessionResolved.set(true),
                error: () => this.$sessionResolved.set(true),
            });
            return;
        }

        if (!session) {
            this.$banned.set(false);
            this.setSession(null);
        }
        this.$sessionResolved.set(true);
    }

    private setSession(user: User | null): void {
        this.$user.set(user);
        if (user) {
            this.permissionsService.applyFromSession(user.siteRoles, user.gameRoles);
        } else {
            this.permissionsService.clear();
        }
    }

    private rolesEqual(left: string[], right: string[]): boolean {
        if (left.length !== right.length) {
            return false;
        }
        const a = [...left].sort();
        const b = [...right].sort();
        return a.every((role, index) => role === b[index]);
    }

    private gameRolesEqual(left: User["gameRoles"], right: User["gameRoles"]): boolean {
        if (left.length !== right.length) {
            return false;
        }
        const a = [...left].sort((x, y) => `${x.gameUrlValue}:${x.code}`.localeCompare(`${y.gameUrlValue}:${y.code}`));
        const b = [...right].sort((x, y) => `${x.gameUrlValue}:${x.code}`.localeCompare(`${y.gameUrlValue}:${y.code}`));
        return a.every((role, index) => role.gameUrlValue === b[index].gameUrlValue && role.code === b[index].code);
    }

    private activeMuteEqual(left: User["activeMute"], right: User["activeMute"]): boolean {
        if (left == null && right == null) {
            return true;
        }
        if (left == null || right == null) {
            return false;
        }
        return left.reason === right.reason && left.endDate.getTime() === right.endDate.getTime();
    }

    private getMenuItems(): NbMenuItem[] {
        return [
            {
                data: "profile",
                link: "/users/profile",
                title: $localize`:@@core.header.menu.profile:Profile`,
                icon: "person-outline",
            },
            {
                data: "logout",
                link: "/users/logout",
                title: $localize`:@@core.header.menu.logout:Logout`,
                icon: "power-outline",
            },
        ];
    }
}
