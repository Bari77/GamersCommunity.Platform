import { AccountDeletionPreviewDto } from "../dto/account-deletion-preview.dto";
import { Leadership } from "./leadership.model";

export class AccountDeletionPreview {
    public constructor(
        public hasPassword: boolean,
        public leaderships: Leadership[],
        public unavailableGames: string[],
    ) {}

    public static fromDto(dto: AccountDeletionPreviewDto): AccountDeletionPreview {
        return new AccountDeletionPreview(
            dto.hasPassword,
            (dto.leaderships ?? []).map((item) => ({ ...item, successor: item.successor || null })),
            dto.unavailableGames ?? [],
        );
    }
}
