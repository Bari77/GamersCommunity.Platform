import { GameRoleAssignment } from "@core/security/acl-roles.util";
import { parseUtcDate } from "@shared/utils/utc-date.util";
import { UserDto } from "../dto/user.dto";
import { ActiveMute } from "./active-mute.model";

export class User {
    public constructor(
        public id: number,
        public publicId: string,
        public nickname: string,
        public discriminator: string,
        public avatarUrl: string,
        public mail: string,
        public lastConnection: Date,
        public idKeycloak: string,
        public siteRoles: string[] = [],
        public gameRoles: GameRoleAssignment[] = [],
        public activeMute: ActiveMute | null = null,
        /** The current terms were never accepted. */
        public termsRequired = false,
        /** The age was never confirmed. */
        public ageRequired = false,
    ) {}

    public static fromDto(dto: UserDto): User {
        return new User(
            Number(dto.id),
            dto.publicId,
            dto.nickname,
            dto.discriminator,
            dto.avatarUrl,
            dto.mail,
            parseUtcDate(dto.lastConnection),
            dto.idKeycloak,
            dto.siteRoles ?? [],
            dto.gameRoles ?? [],
            dto.activeMute
                ? new ActiveMute(
                      dto.activeMute.reason,
                      parseUtcDate(dto.activeMute.endDate),
                      dto.activeMute.rule ?? null,
                  )
                : null,
            dto.termsRequired ?? false,
            dto.ageRequired ?? false,
        );
    }
}
