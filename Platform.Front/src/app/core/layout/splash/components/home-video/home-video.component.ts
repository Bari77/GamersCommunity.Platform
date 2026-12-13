import { AfterViewInit, Component, ElementRef, viewChild } from "@angular/core";
import { environment } from "environments/environment";

const VIDEO = `${environment.assetsBaseUrl}/Videos/world-of-warcraft_intro`;

@Component({
    standalone: true,
    selector: "app-home-video",
    imports: [],
    templateUrl: "./home-video.component.html",
    styleUrl: "./home-video.component.scss",
})
export class HomeVideoComponent implements AfterViewInit {
    public readonly src = `${VIDEO}.mp4`;
    public readonly poster = `${VIDEO}.png`;

    private readonly videoRef = viewChild.required<ElementRef<HTMLVideoElement>>("introVideo");

    public ngAfterViewInit(): void {
        const video = this.videoRef().nativeElement;
        video.muted = true;
        const tryPlay = (): void => {
            void video.play().catch(() => undefined);
        };
        if (video.readyState >= HTMLMediaElement.HAVE_CURRENT_DATA) {
            tryPlay();
        } else {
            video.addEventListener("loadeddata", tryPlay, { once: true });
        }
    }
}
