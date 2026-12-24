export class ActiveMute {
    public constructor(
        public reason: string,
        public endDate: Date,
        public rule: string | null = null,
    ) {}
}
