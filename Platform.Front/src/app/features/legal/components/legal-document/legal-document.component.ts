import { ChangeDetectionStrategy, Component, input, ViewEncapsulation } from "@angular/core";
import { RouterLink, RouterLinkActive } from "@angular/router";
import { LEGAL_VERSION } from "@core/constants/legal.constants";

/** Frame of the legal pages. Its styles reach the projected text, hence no encapsulation. */
@Component({
    standalone: true,
    selector: "app-legal-document",
    changeDetection: ChangeDetectionStrategy.OnPush,
    encapsulation: ViewEncapsulation.None,
    imports: [RouterLink, RouterLinkActive],
    templateUrl: "./legal-document.component.html",
    styleUrl: "./legal-document.component.scss",
})
export class LegalDocumentComponent {
    public readonly heading = input.required<string>();
    public readonly versioned = input(false);

    protected readonly version = LEGAL_VERSION;
}
