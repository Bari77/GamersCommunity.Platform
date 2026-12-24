import { ConductRule } from "@gamerscommunity-dev/gc-ui";

export interface SanctionDialogResult {
    rule: ConductRule;
    reason: string;
    endDate: Date | null;
}
