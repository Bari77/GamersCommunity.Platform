import { Component } from "@angular/core";
import { RouterLink } from "@angular/router";
import { LEGAL_CONTACT } from "@core/constants/legal.constants";
import { LegalDocumentComponent } from "../../components/legal-document/legal-document.component";

@Component({
    standalone: true,
    selector: "app-terms-of-use",
    imports: [RouterLink, LegalDocumentComponent],
    templateUrl: "./terms-of-use.component.html",
})
export class TermsOfUseComponent {
    protected readonly contact = LEGAL_CONTACT;
}
