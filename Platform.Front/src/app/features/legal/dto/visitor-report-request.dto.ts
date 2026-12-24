import { ConductRule } from "@gamerscommunity-dev/gc-ui";

export interface VisitorReportRequestDto {
    linkUrl: string;
    rule: ConductRule;
    reason: string;
    name: string | null;
    email: string | null;
    goodFaith: boolean;
}
