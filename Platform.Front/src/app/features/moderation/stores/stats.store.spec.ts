import { TestBed } from "@angular/core/testing";
import { of, throwError } from "rxjs";
import { StatsDashboardDto } from "../dto/stats-dashboard.dto";
import { gameStatLabel, StatsDashboard } from "../models/stats-dashboard.model";
import { ServiceVersionsService } from "../services/service-versions.service";
import { StatsService } from "../services/stats.service";
import { StatsStore } from "./stats.store";

describe("StatsStore", () => {
    const dto: StatsDashboardDto = {
        generatedAt: "2026-12-14T15:00:00Z",
        platformVersion: "0.1.2",
        community: {
            users: 4,
            newUsers7Days: 1,
            newUsers30Days: 2,
            activeToday: 1,
            active7Days: 2,
            active30Days: 3,
            retention7Days: { cohort: 2, retained: 1, rate: 50 },
            retention30Days: { cohort: 0, retained: 0 },
        },
        days: [{ day: "2026-12-14", signups: 1, active: 2 }],
        moderation: { openReports: 1, reports30Days: 4, handled30Days: 3, medianHandlingHours: 4 },
        social: { posts30Days: 0, messages30Days: 0, friendRequests30Days: 0 },
        games: [
            {
                id: 1,
                title: "Chess Arena",
                urlValue: "/chess-arena",
                logoUrl: "https://chess.example/logo.png",
                frontUrl: "https://chess.example",
                available: true,
                version: "0.1.3",
                lastSeenAt: "2026-12-14T14:58:00Z",
                stats: [
                    { key: "clubs", label: { en: "Clubs", fr: "Clubs FR" }, value: 4, unit: "count", last30Days: 1 },
                ],
            },
            { id: 2, title: "Go Club", urlValue: "/go-club", logoUrl: "", available: false, stats: [] },
        ],
    };
    let service: jasmine.SpyObj<StatsService>;
    let versions: jasmine.SpyObj<ServiceVersionsService>;
    let store: StatsStore;

    beforeEach(() => {
        service = jasmine.createSpyObj<StatsService>("StatsService", ["dashboard"]);
        versions = jasmine.createSpyObj<ServiceVersionsService>("ServiceVersionsService", ["read"]);
        versions.read.and.returnValue(of({ gateway: "0.1.1", shell: "0.1.2", games: { 1: "0.1.3", 2: null } }));
        TestBed.configureTestingModule({
            providers: [
                StatsStore,
                { provide: StatsService, useValue: service },
                { provide: ServiceVersionsService, useValue: versions },
            ],
        });
        store = TestBed.inject(StatsStore);
    });

    it("loads the dashboard and tells which game did not answer", async () => {
        service.dashboard.and.returnValue(of(StatsDashboard.fromDto(dto)));

        await store.reload();

        const dashboard = store.dashboard();
        expect(dashboard?.generatedAt.toISOString()).toBe("2026-12-14T15:00:00.000Z");
        expect(dashboard?.games.map((g) => g.available)).toEqual([true, false]);
        expect(dashboard?.games[0]?.stats[0]?.last30Days).toBe(1);
        expect(dashboard?.games[1]?.stats).toEqual([]);
        expect(store.loading()).toBeFalse();
    });

    it("lists the Gateway, the Platform and every game with the version of each image", async () => {
        service.dashboard.and.returnValue(of(StatsDashboard.fromDto(dto)));

        await store.reload();

        const services = store.services();
        expect(services.map((s) => s.title)).toEqual(["Gateway", "Platform", "Chess Arena", "Go Club"]);
        expect(services.map((s) => s.parts.map((p) => p.version))).toEqual([
            ["0.1.1"],
            ["0.1.2", "0.1.2"],
            ["0.1.3", "0.1.3"],
            [null, null],
        ]);
        expect(services.map((s) => s.online)).toEqual([true, true, true, false]);
        expect(services[2]?.lastSeenAt?.toISOString()).toBe("2026-12-14T14:58:00.000Z");
        expect(services.some((s) => s.drift)).toBeFalse();
        expect(store.versionsLoading()).toBeFalse();
    });

    it("flags a service whose images run different versions", async () => {
        versions.read.and.returnValue(of({ gateway: null, shell: "0.1.1", games: { 1: "0.1.4" } }));
        service.dashboard.and.returnValue(of(StatsDashboard.fromDto(dto)));

        await store.reload();

        expect(store.services().map((s) => s.drift)).toEqual([false, true, true, false]);
    });

    it("stops loading when the Platform refuses", async () => {
        service.dashboard.and.returnValue(throwError(() => new Error("403")));

        await expectAsync(store.reload()).toBeRejected();

        expect(store.dashboard()).toBeNull();
        expect(store.loading()).toBeFalse();
    });

    it("prints a game's label in the reader's language, English otherwise", () => {
        const [stat] = StatsDashboard.fromDto(dto).games.flatMap((game) => game.stats);

        expect(stat && gameStatLabel(stat, "fr-FR")).toBe("Clubs FR");
        expect(stat && gameStatLabel(stat, "de-DE")).toBe("Clubs");
    });
});
