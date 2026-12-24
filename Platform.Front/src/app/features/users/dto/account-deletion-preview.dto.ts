import { LeadershipDto } from "./leadership.dto";

export interface AccountDeletionPreviewDto {
    hasPassword: boolean;
    leaderships?: LeadershipDto[] | null;
    unavailableGames?: string[] | null;
}
