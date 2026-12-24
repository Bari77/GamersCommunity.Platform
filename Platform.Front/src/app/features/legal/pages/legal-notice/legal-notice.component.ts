import { Component } from "@angular/core";
import { RouterLink } from "@angular/router";
import { LEGAL_CONTACT } from "@core/constants/legal.constants";
import { LegalDocumentComponent } from "../../components/legal-document/legal-document.component";

@Component({
    standalone: true,
    selector: "app-legal-notice",
    imports: [RouterLink, LegalDocumentComponent],
    templateUrl: "./legal-notice.component.html",
})
export class LegalNoticeComponent {
    protected readonly contact = LEGAL_CONTACT;
}
