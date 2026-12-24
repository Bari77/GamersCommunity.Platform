# Spec — Staff and sanctions

Site-wide moderation. Accounts (`Accounts`) only prove who signs in; **authorization lives here** (`UserSiteRole` / `UserGameRole`). Guild / LFG moderation stays in the game remotes.

Locked decisions:

- Mute does **not** block DMs or profile-wall posts. It blocks future public recruitment (enforced by the game remote when LFG ships).
- Player reports are in this spec (E7): staff need an intake queue before bans.

## E1 — AuthZ source of truth

- [x] `Users.Load` / `Touch` return `siteRoles` + `gameRoles[{ gameUrlValue, code }]`
- [x] Consumer helper `RequireSiteRole("admin" | "moderator")` (admin implies moderator)
- [x] Signup assigns site role `member`
- [x] Bootstrap first admin (`AdminAccountSeed`, password from `ADMIN_PASSWORD`)
- [x] Front `PermissionsService` + route guard `/moderation` from the session payload (not JWT realm roles)
- [x] Active **ban** also blocks Messages / Posts / Friends, not only `Users.Load`

## E2 — Sanctions (extend `Banned`)

Reuse `Banned` (`BeginDate`, `EndDate`, `Entitled`, `IdModo`, `IdUserBan`). Add:

- [x] `Kind`: `mute` | `ban`
- [x] `EndDate` nullable — `null` = permanent (ban only)
- [x] `RevokedAt` to lift a sanction without deleting history
- [x] Mute: moderator + admin, duration required
- [x] Ban: admin only, temporary or permanent
- [x] `Rule`: the broken rule of the terms of use, required and shown to the player with the reason

## E3 — Staff user directory

- [x] Private action `Users.StaffList` (do not reuse public `Search`)
- [x] Pagination via `PublicId` / date
- [x] Filters: nick `#discr`, site role, active sanction (`none` / `muted` / `banned`), last connection
- [x] UI `/moderation/users` + `/moderation/users/:publicId` (sanctions + roles)
- [x] Row actions follow caller role (mute vs ban vs ranks)

## E4 — Mute, player-facing

- [x] Shell banner: muted by a moderator, reason, remaining time
- [x] Notification `Kind = sanction`
- [x] Persist + display only this spec; LFG create/update enforcement is the game remote’s job

## E5 — Admin bans

- [x] From staff profile or a report: temporary (`EndDate`) or permanent (`EndDate` null)
- [x] Banned account: `Users.Load` → `BANNED` + session cut
- [x] Lift ban = set `RevokedAt`
- [x] Screen `/users/banned`: reason, rule, dates (`AccountData.GetBan`), how to contest, data export and account deletion

## E6 — Ranks (admin only)

- [x] Assign / remove `UserSiteRole` (one site role: `member` | `moderator` | `admin`)
- [x] Assign / remove `UserGameRole` per game (admin / moderator / member)
- [x] Guardrails: cannot sanction self; moderator cannot sanction an admin; cannot remove the last admin
- [x] Nebular ACL codes (`admin`, `moderator`, plus per-game `admin_*` / `moderator_*`) map to these DB roles

## E7 — Reports

- [x] `Reports`: reporter, target user, reason, status (`open` / `actioned` / `dismissed`), optional link (profile / whisper)
- [x] “Report” on public profile (DM entry later)
- [x] “Report” on a public chat message of a game: the game quotes the message (`IPlatformReportsClient`); one open report per reporter and message
- [x] Queue `/moderation/reports` → mute or ban
- [x] Every report names the broken rule and gives details (8 to 1000 characters)
- [x] The reporter is notified on receipt, then of the decision
- [x] `/legal/report`: anyone reports a content without an account (`Reports.Submit`, rate limited). The page shows a reference; no email is sent, staff answers from a prefilled email

## Site permission matrix

| Action                        | Site moderator | Site admin |
| ----------------------------- | -------------- | ---------- |
| Access `/moderation`          | yes            | yes        |
| Paginated user list + filters | yes            | yes        |
| Handle a report               | yes            | yes        |
| Mute + lift mute              | yes            | yes        |
| Ban / unban                   | no             | yes        |
| Promote / demote site roles   | no             | yes        |
| Per-game roles                | no             | yes        |

## Gateway resources

Staff checks run in the Consumer (Gateway has no role notion today): Private + `RequireSiteRole`.

| Resource                      | Public            | Private (auth) | Staff                         |
| ----------------------------- | ----------------- | -------------- | ----------------------------- |
| Users                         | Load, Search, Get | Update, Touch  | StaffList                     |
| Reports                       | Submit            | Create         | List, Update                  |
| Sanctions (`Banned`)          | —                 | —              | List, Create, Update (revoke) |
| AccountData                   | —                 | GetBan         | —                             |
| UserSiteRoles / UserGameRoles | —                 | —              | Update (admin)                |

## Out of scope

- Guild / game-wall moderation
- LFG mute enforcement (mute row already exists)
- Legacy `Rank` / `Right` / `RankRight` — dropped (migration `DropLegacyRankRight`)
- Roles in the access token as authorization source — no
