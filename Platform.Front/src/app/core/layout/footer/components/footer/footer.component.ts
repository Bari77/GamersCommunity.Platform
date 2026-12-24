import { Component, computed } from "@angular/core";
import { RouterLink } from "@angular/router";

@Component({
    standalone: true,
    selector: "app-footer",
    imports: [RouterLink],
    templateUrl: "./footer.component.html",
    styleUrl: "./footer.component.scss",
})
export class FooterComponent {
    public readonly year = computed(() => new Date().getFullYear());
}
