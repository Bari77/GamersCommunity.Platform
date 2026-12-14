import { formatDate } from "@angular/common";
import { Component, computed, inject, input, LOCALE_ID } from "@angular/core";

export interface DayValue {
    day: string;
    value: number;
}

interface Bar {
    x: number;
    y: number;
    height: number;
    hit: number;
    tooltip: string;
}

const WIDTH = 300;
const HEIGHT = 80;
const GAP = 2;

/** One series per day as thin bars on a shared baseline, with the value of each day on hover. */
@Component({
    standalone: true,
    selector: "app-day-bars",
    templateUrl: "./day-bars.component.html",
    styleUrl: "./day-bars.component.scss",
})
export class DayBarsComponent {
    public readonly days = input.required<DayValue[]>();
    public readonly label = input.required<string>();

    public readonly width = WIDTH;
    public readonly height = HEIGHT;

    public readonly max = computed(() => Math.max(0, ...this.days().map((d) => d.value)));
    public readonly first = computed(() => this.format(this.days()[0]?.day));
    public readonly last = computed(() => this.format(this.days().at(-1)?.day));

    public readonly bars = computed<Bar[]>(() => {
        const days = this.days();
        const slot = WIDTH / Math.max(days.length, 1);
        const max = this.max() || 1;
        return days.map((d, i) => {
            const height = d.value === 0 ? 0 : Math.max(2, (d.value / max) * (HEIGHT - 4));
            return {
                x: i * slot + GAP / 2,
                y: HEIGHT - height,
                height,
                hit: slot,
                tooltip: `${this.format(d.day)} : ${d.value}`,
            };
        });
    });

    public readonly barWidth = computed(() => WIDTH / Math.max(this.days().length, 1) - GAP);

    private readonly locale = inject(LOCALE_ID);

    private format(day: string | undefined): string {
        return day ? formatDate(day, "d MMM", this.locale) : "";
    }
}
