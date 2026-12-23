import { HttpClient, provideHttpClient, withInterceptors } from "@angular/common/http";
import { HttpTestingController, provideHttpClientTesting } from "@angular/common/http/testing";
import { TestBed } from "@angular/core/testing";
import { Router } from "@angular/router";
import { NbToastrService } from "@nebular/theme";
import { environment } from "environments/environment";
import { errorInterceptor } from "./error.interceptor";

describe("errorInterceptor", () => {
    const url = `${environment.apiUrl}/anygame/LfgAds/actions/Create`;
    let toastr: { warning: jasmine.Spy; danger: jasmine.Spy };

    beforeEach(() => {
        toastr = { warning: jasmine.createSpy("warning"), danger: jasmine.createSpy("danger") };
        TestBed.configureTestingModule({
            providers: [
                provideHttpClient(withInterceptors([errorInterceptor])),
                provideHttpClientTesting(),
                { provide: NbToastrService, useValue: toastr },
                { provide: Router, useValue: { navigate: jasmine.createSpy("navigate") } },
            ],
        });
    });

    function refuse(code: string): void {
        TestBed.inject(HttpClient)
            .post(url, {})
            .subscribe({ error: () => undefined });
        TestBed.inject(HttpTestingController)
            .expectOne(url)
            .flush({ Code: code }, { status: 500, statusText: "Internal Server Error" });
    }

    it("tells why the chat rules refused a message", () => {
        refuse("MESSAGE_LINK");
        expect(toastr.warning).toHaveBeenCalledOnceWith("Links to this site are not allowed here.", "Message not sent");
        expect(toastr.danger).not.toHaveBeenCalled();
    });

    it("keeps the general message for any other failure", () => {
        refuse("MS_ERROR");
        expect(toastr.warning).not.toHaveBeenCalled();
        expect(toastr.danger).toHaveBeenCalledTimes(1);
    });
});
