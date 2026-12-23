import { HttpClient, provideHttpClient, withInterceptors } from "@angular/common/http";
import { HttpTestingController, provideHttpClientTesting } from "@angular/common/http/testing";
import { fakeAsync, TestBed, tick } from "@angular/core/testing";
import { ShellToastrService } from "@core/services/shell-toastr.service";
import { environment } from "environments/environment";
import { successInterceptor } from "./success.interceptor";

describe("successInterceptor", () => {
    const url = `${environment.apiUrl}/platform/users/42`;
    let http: HttpClient;
    let httpMock: HttpTestingController;
    let toastr: { shownCount: number; success: jasmine.Spy };

    beforeEach(() => {
        toastr = { shownCount: 0, success: jasmine.createSpy("success") };
        TestBed.configureTestingModule({
            providers: [
                provideHttpClient(withInterceptors([successInterceptor])),
                provideHttpClientTesting(),
                { provide: ShellToastrService, useValue: toastr },
            ],
        });
        http = TestBed.inject(HttpClient);
        httpMock = TestBed.inject(HttpTestingController);
    });

    afterEach(() => httpMock.verify());

    it("confirms an accepted change once", fakeAsync(() => {
        http.put(url, {}).subscribe();
        httpMock.expectOne(url).flush({});
        tick();
        expect(toastr.success).toHaveBeenCalledOnceWith("Your changes have been saved.", "Changes saved");
    }));

    it("leaves the word to a page showing its own toast", fakeAsync(() => {
        http.put(url, {}).subscribe(() => toastr.shownCount++);
        httpMock.expectOne(url).flush({});
        tick();
        expect(toastr.success).not.toHaveBeenCalled();
    }));

    it("confirms neither a refusal nor a change that did not happen", fakeAsync(() => {
        http.put(url, {}).subscribe({ error: () => undefined });
        httpMock.expectOne(url).flush({}, { status: 400, statusText: "Bad Request" });
        http.put(url, {}).subscribe();
        httpMock.expectOne(url).flush(false);
        tick();
        expect(toastr.success).not.toHaveBeenCalled();
    }));

    it("ignores calls made outside the API", fakeAsync(() => {
        http.put("https://elsewhere.example/thing", {}).subscribe();
        httpMock.expectOne("https://elsewhere.example/thing").flush({});
        tick();
        expect(toastr.success).not.toHaveBeenCalled();
    }));
});
