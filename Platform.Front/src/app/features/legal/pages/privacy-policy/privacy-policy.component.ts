import { Component } from "@angular/core";

import { LEGAL_CONTACT, LEGAL_PUBLISHER } from "@core/constants/legal.constants";
import { LegalDocumentComponent } from "../../components/legal-document/legal-document.component";

@Component({
    standalone: true,
    selector: "app-privacy-policy",
    imports: [LegalDocumentComponent],
    templateUrl: "./privacy-policy.component.html",
})
export class PrivacyPolicyComponent {
    protected readonly contact = LEGAL_CONTACT;
    protected readonly publisher = LEGAL_PUBLISHER;
}
