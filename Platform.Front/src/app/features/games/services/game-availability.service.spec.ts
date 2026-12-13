import { provideHttpClient } from "@angular/common/http";
import { HttpTestingController, provideHttpClientTesting } from "@angular/common/http/testing";
import { TestBed } from "@angular/core/testing";
import { environment } from "environments/environment";
import { GameAvailabilityService } from "./game-availability.service";

describe("GameAvailabilityService", () => {
    let service: GameAvailabilityService;
    let http: HttpTestingController;

    beforeEach(() => {
        TestBed.configureTestingModule({
            providers: [provideHttpClient(), provideHttpClientTesting()],
        });
        service = TestBed.inject(GameAvailabilityService);
        http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => {
        http.verify();
    });

    it("closes a game the Gateway does not list, but none when it has not answered", () => {
        expect(GameAvailabilityService.isAvailable(new Map(), "/chess-arena")).toBeFalse();
        expect(GameAvailabilityService.isAvailable(null, "/chess-arena")).toBeTrue();
    });

    it("maps gateway availability items by API segment", () => {
        let statuses: Map<string, boolean> | null = null;
        service.list().subscribe((value) => (statuses = value));

        const req = http.expectOne(`${environment.apiUrl}/gateway/availability`);
        req.flush({
            items: [
                { id: "chessarena", available: false },
                { id: "SomeNewGame", available: true },
            ],
        });

        expect(statuses!.get("chessarena")).toBeFalse();
        expect(statuses!.get("somenewgame")).toBeTrue();
        expect(GameAvailabilityService.isAvailable(statuses, "/chess-arena")).toBeFalse();
    });

    it("returns nothing when the gateway call fails", () => {
        let statuses: Map<string, boolean> | null | undefined;
        service.list().subscribe((value) => (statuses = value));

        http.expectOne(`${environment.apiUrl}/gateway/availability`).flush("down", {
            status: 503,
            statusText: "Service Unavailable",
        });

        expect(statuses).toBeNull();
    });
});
