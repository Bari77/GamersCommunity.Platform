import { provideHttpClient } from "@angular/common/http";
import { HttpTestingController, provideHttpClientTesting } from "@angular/common/http/testing";
import { TestBed } from "@angular/core/testing";
import { environment } from "environments/environment";
import { FrontVersions } from "../models/front-versions.model";
import { GameStats } from "../models/stats-dashboard.model";
import { ServiceVersionsService } from "./service-versions.service";

describe("ServiceVersionsService", () => {
    let service: ServiceVersionsService;
    let http: HttpTestingController;

    const game = (id: number, frontUrl: string | null): GameStats => ({
        id,
        title: `Game ${id}`,
        logoUrl: "",
        frontUrl,
        available: true,
        version: null,
        lastSeenAt: null,
        stats: [],
    });

    beforeEach(() => {
        TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
        service = TestBed.inject(ServiceVersionsService);
        http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => http.verify());

    it("reads the Gateway and the version.json of the shell and of each game front", () => {
        let versions: FrontVersions | null = null;
        service
            .read([game(1, "https://chess.example/"), game(2, "https://go.example"), game(3, null)])
            .subscribe((v) => (versions = v));

        http.expectOne(`${environment.apiUrl}/gateway/version`).flush({ version: "0.1.1" });
        http.expectOne("/version.json").flush({ version: " 0.1.2 " });
        http.expectOne("https://chess.example/version.json").flush({ version: "0.1.3" });
        // An image built without a tag writes an empty version.
        http.expectOne("https://go.example/version.json").flush({ version: "" });

        expect(versions!).toEqual({ gateway: "0.1.1", shell: "0.1.2", games: { 1: "0.1.3", 2: null, 3: null } });
    });

    it("shows a version that cannot be read as unknown", () => {
        let versions: FrontVersions | null = null;
        service.read([]).subscribe((v) => (versions = v));

        http.expectOne(`${environment.apiUrl}/gateway/version`).flush("down", { status: 503, statusText: "Down" });
        http.expectOne("/version.json").flush("<html>", { status: 404, statusText: "Not Found" });

        expect(versions!).toEqual({ gateway: null, shell: null, games: {} });
    });
});
