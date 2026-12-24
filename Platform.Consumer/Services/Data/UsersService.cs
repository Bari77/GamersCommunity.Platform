using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Platform.Consumer.Configuration;
using Platform.Consumer.Integration;
using Platform.Consumer.Models;
using Platform.Consumer.Security;
using Platform.Consumer.Utils;
using Platform.Consumer.Validators;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Consumer.Services.Data;

/// <summary>
/// Specialized table service for handling <see cref="User"/> entities.
/// </summary>
/// <remarks>
/// <para>
/// This service inherits from <see cref="GenericDataService{TContext, TEntity}"/>,
/// binding it to the <see cref="GamersCommunityDbContext"/> database context and the <see cref="User"/> entity type.
/// </para>
/// <para>
/// It exposes all generic CRUD operations (List, Get, Update, Delete, etc.) implemented
/// in <see cref="GenericDataService{TContext, TEntity}"/>, while associating them with the logical table name <c>"Users"</c>.
/// </para>
/// </remarks>
/// <param name="context">
/// The database context used to access the <c>Users</c> table.
/// Typically injected by dependency injection.
/// </param>
/// <param name="otps">Application settings (avatar ranges and base URL).</param>
/// <param name="identityPublisher">Publishes user identity changes to game services.</param>
public class UsersService(
    GamersCommunityDbContext context,
    IOptions<AppSettings> otps,
    IUserIdentityPublisher identityPublisher) : GenericDataService<GamersCommunityDbContext, User>(context, "Users")
{
    /// <summary>
    /// Random number generator
    /// </summary>
    private static readonly Random Random = new();

    /// <summary>
    /// App settings options value
    /// </summary>
    private readonly AppSettings _appSettings = otps.Value;

    public override async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        switch (message.Action)
        {
            case "Load":
                // The identity only comes from the access token, never from the request.
                if (!Guid.TryParse(message.Caller?.Subject, out var idKeycloak))
                {
                    throw new UnauthorizedException("UNAUTHORIZED", "Authenticated caller required");
                }

                if (string.IsNullOrEmpty(message.Data))
                {
                    throw new BadRequestException("MANDATORY", "Data mandatory");
                }

                var info = ConsumerParamParser.ToObject<LoadRequest>(message.Data);
                var user = await Context.Users.FirstOrDefaultAsync(f => f.IdKeycloak == idKeycloak, ct);

                if (user != null)
                    return JsonSafe.Serialize(await OpenSessionAsync(user, rejectBan: true, ct));

                if (string.IsNullOrEmpty(info.Nickname))
                {
                    throw new BadRequestException("NICKNAME_MANDATORY", "Nickname mandatory");
                }

                // The token of a deleted account stays valid a few minutes: it must not bring the player back.
                if (!await Context.Accounts.AnyAsync(a => a.Id == idKeycloak, ct))
                    throw new UnauthorizedException("SESSION_EXPIRED", "This account no longer exists");

                user = new()
                {
                    IdKeycloak = idKeycloak,
                    Mail = message.Caller?.Email,
                    Nickname = info.Nickname,
                };
                return JsonSafe.Serialize(await SignupAsync(user, ct));

            case "Update":
                return JsonSafe.Serialize(await UpdateUserAsync(message, ct));

            case "Search":
                return JsonSafe.Serialize(await SearchPublicAsync(message, ct));

            case "Get":
                return JsonSafe.Serialize(await GetPublicAsync(message, ct));

            case "Touch":
                return JsonSafe.Serialize(await TouchPresenceAsync(message, ct));

            case "StaffList":
                return JsonSafe.Serialize(await StaffListAsync(message, ct));

            case "StaffGet":
                return JsonSafe.Serialize(await StaffGetAsync(message, ct));

            case "AcceptTerms":
                return JsonSafe.Serialize(await AcceptTermsAsync(message, ct));

            case "Sanctions":
                return JsonSafe.Serialize(await CallerSanctionsAsync(message, ct));

            case "IsGameModerator":
                return JsonSafe.Serialize(await IsGameModeratorAsync(message, ct));
        }

        return await base.HandleAsync(message, ct);
    }

    /// <summary>
    /// Sanctions of the caller, for a game microservice about to accept a publication. Mutes and
    /// bans stay owned by Platform and are never copied into a game database, so the game asks
    /// this action every time rather than reading a replicated column.
    /// </summary>
    private async Task<CallerSanctionsDto> CallerSanctionsAsync(BusMessage message, CancellationToken ct)
    {
        var user = await CallerAuth.RequireUserAsync(Context, message, ct);
        var mute = await CallerAuth.ActiveMuteAsync(Context, user.Id, ct);

        return new CallerSanctionsDto
        {
            UserPublicId = user.PublicId,
            Banned = await CallerAuth.HasActiveBanAsync(Context, user.Id, ct),
            ActiveMute = mute is { EndDate: { } end }
                ? new ActiveMuteDto { Reason = mute.Entitled, EndDate = end }
                : null,
        };
    }

    /// <summary>
    /// Tells a game microservice whether the caller may moderate its content: staff of the site, or of
    /// that game. Roles stay owned by Platform, so the game asks every time. Like <c>Sanctions</c>, this
    /// action is internal to the bus and not routed by the gateway.
    /// </summary>
    private async Task<GameModeratorDto> IsGameModeratorAsync(BusMessage message, CancellationToken ct)
    {
        var user = await CallerAuth.RequireUserAsync(Context, message, ct);
        if (string.IsNullOrEmpty(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        var gameId = ConsumerParamParser.ToObject<GameModeratorRequest>(message.Data).GameId;
        return new GameModeratorDto
        {
            IsModerator = !await CallerAuth.HasActiveBanAsync(Context, user.Id, ct)
                && await CallerAuth.ModeratesGameAsync(Context, user.Id, gameId, ct),
        };
    }

    /// <summary>
    /// The player accepts the terms in force, and gives their age if the account is older than the check.
    /// </summary>
    private async Task<SessionUserDto> AcceptTermsAsync(BusMessage message, CancellationToken ct)
    {
        var user = await CallerAuth.RequireUserAsync(Context, message, ct);
        if (string.IsNullOrEmpty(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        var request = ConsumerParamParser.ToObject<AcceptTermsRequest>(message.Data);
        var account = await Context.Accounts.FirstOrDefaultAsync(a => a.Id == user.IdKeycloak, ct)
            ?? throw new UnauthorizedException("SESSION_EXPIRED", "This account no longer exists");

        TermsPolicy.Accept(account, request.TermsVersion, request.BirthDate);
        await Context.SaveChangesAsync(ct);
        return await OpenSessionAsync(user, rejectBan: true, ct);
    }

    private async Task<SessionUserDto> TouchPresenceAsync(BusMessage message, CancellationToken ct)
    {
        var user = await CallerAuth.RequireUserAsync(Context, message, ct);
        return await OpenSessionAsync(user, rejectBan: true, ct);
    }

    private async Task<List<StaffUserDto>> StaffListAsync(BusMessage message, CancellationToken ct)
    {
        await CallerAuth.RequireSiteRoleAsync(Context, message, SiteRoleCodes.Moderator, ct);

        var request = string.IsNullOrWhiteSpace(message.Data)
            ? new StaffListRequest()
            : ConsumerParamParser.ToObject<StaffListRequest>(message.Data);

        var take = request.Take is > 0 and <= 50 ? request.Take : 25;
        var users = Context.Users.AsNoTracking().Where(u => u.DeletedAt == null);

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var query = request.Query.Trim();
            if (query.Length > 64)
                throw new BadRequestException("QUERY_TOO_LONG", "Search query is too long");

            var hashIndex = query.IndexOf('#');
            if (hashIndex >= 0)
            {
                var nickname = query[..hashIndex].Trim();
                var discriminator = query[(hashIndex + 1)..].Trim();
                if (nickname.Length > 0)
                    users = users.Where(u => u.Nickname.StartsWith(nickname));
                if (discriminator.Length > 0)
                    users = users.Where(u => u.Discriminator.StartsWith(discriminator));
            }
            else
            {
                users = users.Where(u => u.Nickname.Contains(query));
            }
        }

        if (!string.IsNullOrWhiteSpace(request.SiteRole))
        {
            var role = request.SiteRole.Trim();
            users = users.Where(u => u.UserSiteRoles.Any(r => r.IdSiteRoleNavigation.Code == role));
        }

        if (request.LastConnectionAfter is { } after)
            users = users.Where(u => u.LastConnection != null && u.LastConnection >= after);
        if (request.LastConnectionBefore is { } before)
            users = users.Where(u => u.LastConnection != null && u.LastConnection <= before);

        if (request.AfterPublicId is { } cursorId && request.AfterLastConnection is { } cursorDate)
        {
            users = users.Where(u =>
                u.LastConnection < cursorDate
                || (u.LastConnection == cursorDate && u.PublicId.CompareTo(cursorId) < 0)
                || (u.LastConnection == null && cursorDate != DateTime.MinValue));
        }

        var now = DateTime.UtcNow;
        if (request.Sanction is { } sanction && sanction.Length > 0)
        {
            users = sanction switch
            {
                SanctionFilters.Banned => users.Where(u => u.BannedIdUserBanNavigations.Any(s =>
                    s.Kind == SanctionKinds.Ban && s.RevokedAt == null && s.BeginDate <= now
                    && (s.EndDate == null || now <= s.EndDate))),
                SanctionFilters.Muted => users.Where(u =>
                    !u.BannedIdUserBanNavigations.Any(s =>
                        s.Kind == SanctionKinds.Ban && s.RevokedAt == null && s.BeginDate <= now
                        && (s.EndDate == null || now <= s.EndDate))
                    && u.BannedIdUserBanNavigations.Any(s =>
                        s.Kind == SanctionKinds.Mute && s.RevokedAt == null && s.BeginDate <= now
                        && (s.EndDate == null || now <= s.EndDate))),
                SanctionFilters.None => users.Where(u => !u.BannedIdUserBanNavigations.Any(s =>
                    s.RevokedAt == null && s.BeginDate <= now && (s.EndDate == null || now <= s.EndDate))),
                _ => throw new BadRequestException("INVALID_SANCTION", "Sanction filter is invalid"),
            };
        }

        var rows = await users
            .Include(u => u.UserSiteRoles).ThenInclude(r => r.IdSiteRoleNavigation)
            .Include(u => u.UserGameRoles).ThenInclude(r => r.IdGameRoleNavigation).ThenInclude(r => r.IdGameNavigation)
            .Include(u => u.BannedIdUserBanNavigations)
            .OrderByDescending(u => u.LastConnection)
            .ThenByDescending(u => u.PublicId)
            .Take(take)
            .ToListAsync(ct);

        return rows.Select(ToStaffUser).ToList();
    }

    private async Task<StaffUserDetailDto> StaffGetAsync(BusMessage message, CancellationToken ct)
    {
        await CallerAuth.RequireSiteRoleAsync(Context, message, SiteRoleCodes.Moderator, ct);

        if (message.PublicId is not Guid publicId)
            throw new BadRequestException("ID_MANDATORY", "Id mandatory");

        var user = await Context.Users.AsNoTracking()
            .Include(u => u.UserSiteRoles).ThenInclude(r => r.IdSiteRoleNavigation)
            .Include(u => u.UserGameRoles).ThenInclude(r => r.IdGameRoleNavigation).ThenInclude(r => r.IdGameNavigation)
            .Include(u => u.BannedIdUserBanNavigations)
            .FirstOrDefaultAsync(u => u.PublicId == publicId, ct)
            ?? throw new NotFoundException("NOT_FOUND", "Cannot find ressource");

        var modoIds = user.BannedIdUserBanNavigations.Select(s => s.IdModo).Distinct().ToList();
        var modos = await Context.Users.AsNoTracking()
            .Where(u => modoIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, ct);

        var now = DateTime.UtcNow;
        var sanctions = user.BannedIdUserBanNavigations
            .OrderByDescending(s => s.CreationDate)
            .Select(s =>
            {
                modos.TryGetValue(s.IdModo, out var modo);
                var active = s.RevokedAt == null && s.BeginDate <= now && (s.EndDate == null || now <= s.EndDate);
                return new SanctionDto
                {
                    PublicId = s.PublicId,
                    Kind = s.Kind,
                    Entitled = s.Entitled,
                    Rule = s.Rule,
                    BeginDate = s.BeginDate,
                    EndDate = s.EndDate,
                    RevokedAt = s.RevokedAt,
                    ModoPublicId = modo?.PublicId ?? Guid.Empty,
                    ModoNickname = modo?.Nickname ?? "",
                    Active = active,
                };
            })
            .ToList();

        var summary = ToStaffUser(user);
        return new StaffUserDetailDto
        {
            Id = summary.Id,
            PublicId = summary.PublicId,
            Nickname = summary.Nickname,
            Discriminator = summary.Discriminator,
            AvatarUrl = summary.AvatarUrl,
            LastConnection = summary.LastConnection,
            SiteRoles = summary.SiteRoles,
            GameRoles = summary.GameRoles,
            Sanction = summary.Sanction,
            Sanctions = sanctions,
        };
    }

    private async Task<List<PublicUserProfile>> SearchPublicAsync(BusMessage message, CancellationToken ct)
    {
        var query = string.Empty;
        if (!string.IsNullOrWhiteSpace(message.Data))
        {
            var request = ConsumerParamParser.ToObject<UserSearchRequest>(message.Data);
            query = (request.Query ?? string.Empty).Trim();
        }

        if (query.Length < 1)
        {
            throw new BadRequestException("QUERY_MANDATORY", "Search query mandatory");
        }

        if (query.Length > 64)
        {
            throw new BadRequestException("QUERY_TOO_LONG", "Search query is too long");
        }

        var hashIndex = query.IndexOf('#');
        var users = Context.Users.AsNoTracking().Where(u => u.DeletedAt == null);

        if (hashIndex >= 0)
        {
            var nickname = query[..hashIndex].Trim();
            var discriminator = query[(hashIndex + 1)..].Trim();

            if (nickname.Length == 0 && discriminator.Length == 0)
            {
                throw new BadRequestException("QUERY_MANDATORY", "Search query mandatory");
            }

            if (nickname.Length > 0)
            {
                users = users.Where(u => u.Nickname.StartsWith(nickname));
            }

            if (discriminator.Length > 0)
            {
                users = users.Where(u => u.Discriminator.StartsWith(discriminator));
            }
        }
        else
        {
            users = users.Where(u => u.Nickname.Contains(query));
        }

        var rows = await users
            .OrderBy(u => u.Nickname)
            .ThenBy(u => u.Discriminator)
            .Take(25)
            .ToListAsync(ct);

        return rows.Select(PublicUserProfile.FromEntity).ToList();
    }

    private async Task<PublicUserProfile> GetPublicAsync(BusMessage message, CancellationToken ct)
    {
        var entity = await ResolveAsync(message, ct);
        if (entity.DeletedAt is not null)
            throw new NotFoundException("NOT_FOUND", "Cannot find ressource");

        return PublicUserProfile.FromEntity(entity);
    }

    private async Task<User> UpdateUserAsync(BusMessage message, CancellationToken ct)
    {
        if (message.Caller?.Subject is not { } subject || !Guid.TryParse(subject, out var idKeycloak))
        {
            throw new UnauthorizedException("UNAUTHORIZED", "Authenticated caller required");
        }

        if (string.IsNullOrEmpty(message.Data))
        {
            throw new BadRequestException("MANDATORY", "Data mandatory");
        }

        if (message.PublicId is not Guid publicId)
        {
            throw new BadRequestException("ID_MANDATORY", "Id mandatory");
        }

        var request = ConsumerParamParser.ToObject<UpdateUserRequest>(message.Data);
        if (request.AvatarId is null && request.Nickname is null)
        {
            throw new BadRequestException("NO_CHANGES", "At least one updatable field is required");
        }

        // Load tracked: consumer DbContext is long-lived; avoid Context.Update on a second instance.
        var user = await Context.Users.FirstOrDefaultAsync(u => u.PublicId == publicId, ct)
            ?? throw new NotFoundException("NOT_FOUND", "Cannot find ressource");

        if (user.IdKeycloak != idKeycloak)
        {
            throw new ForbiddenException("FORBIDDEN", "Cannot update another user");
        }

        if (request.AvatarId is int avatarId)
        {
            var min = _appSettings.AvatarSettings.MinRangeAvatarId;
            var max = _appSettings.AvatarSettings.MaxRangeAvatarId;
            if (avatarId < min || avatarId > max)
            {
                throw new BadRequestException("INVALID_AVATAR", $"Avatar id must be between {min} and {max}");
            }

            user.AvatarUrl = _appSettings.AvatarSettings.UrlOf(avatarId);
        }

        if (request.Nickname is not null)
        {
            UserValidator.ValidateNickname(request.Nickname);
            if (!string.Equals(user.Nickname, request.Nickname, StringComparison.Ordinal))
            {
                var nicknameTaken = await Context.Users.AnyAsync(
                    u => u.Id != user.Id && u.Nickname == request.Nickname && u.Discriminator == user.Discriminator,
                    ct);
                if (nicknameTaken)
                {
                    throw new BadRequestException("NICKNAME_TAKEN", "Nickname already taken with this discriminator");
                }

                user.Nickname = request.Nickname;
            }
        }

        user.ModificationDate = DateTime.UtcNow;
        await Context.SaveChangesAsync(ct);
        await identityPublisher.PublishAsync(user, ct);
        return user;
    }

    /// <summary>
    /// Creates a new user account in the database if no existing account matches the provided nickname and discriminator.
    /// This method generates a unique discriminator (4-digit numeric code) and a random avatar before saving the user.
    /// Once created, the user is automatically logged in via <see cref="LoginAsync(User, CancellationToken)"/>.
    /// </summary>
    /// <param name="entity">The user entity to create.</param>
    /// <param name="ct">A cancellation token to observe while waiting for the task to complete.</param>
    /// <returns>The newly created and logged-in <see cref="User"/> entity.</returns>
    private async Task<SessionUserDto> SignupAsync(User entity, CancellationToken ct = default)
    {
        UserValidator.ValidateNickname(entity.Nickname);

        do
        {
            entity.Discriminator = DiscriminatorHelper.GetRandomDiscriminator();
        }
        while (await Context.Users.AnyAsync(u => u.Nickname == entity.Nickname && u.Discriminator == entity.Discriminator, ct));

        entity.AvatarUrl = GetRandomAvatar();
        entity.CreationDate = DateTime.UtcNow;
        entity.ModificationDate = DateTime.UtcNow;

        await CreateAsync(entity, ct);
        return await OpenSessionAsync(entity, rejectBan: false, ct);
    }

    /// <summary>
    /// Opens a session for a user already loaded by the caller. A ban check and the mute share one
    /// read of <c>Banned</c>. Site role codes are loaded once and reused on the session.
    /// </summary>
    private async Task<SessionUserDto> OpenSessionAsync(User user, bool rejectBan, CancellationToken ct)
    {
        var mute = rejectBan
            ? await CallerAuth.RejectBanAndLoadMuteAsync(Context, user.Id, ct)
            : null;
        var (loggedIn, siteRoles) = await LoginAsync(user, ct);
        return await ToSessionAsync(loggedIn, siteRoles, mute, ct);
    }

    /// <summary>
    /// Refreshes <see cref="User.LastConnection"/> and <see cref="User.ModificationDate"/> on the
    /// already tracked user. The row is not read again: those two values were set in memory.
    /// </summary>
    /// <returns>The same user and the site role codes held after the login.</returns>
    private async Task<(User User, List<string> SiteRoles)> LoginAsync(User entity, CancellationToken ct = default)
    {
        entity.LastConnection = DateTime.UtcNow;
        entity.ModificationDate = DateTime.UtcNow;
        await UpdateAsync(entity.Id, entity, ct);
        await RecordActivityAsync(entity.Id, ct);
        var siteRoles = await EnsureSiteRoleAsync(entity, ct);

        // Covers Load, Touch and Signup: every session start refreshes the identity held by
        // the game microservices, which is what backfills a subscriber joining late.
        await identityPublisher.PublishAsync(entity, ct);

        return (entity, siteRoles);
    }

    /// <summary>
    /// Marks the user active today (UTC), once a day, for the administration dashboard.
    /// </summary>
    private async Task RecordActivityAsync(int userId, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (await Context.UserActivityDays.AnyAsync(a => a.IdUser == userId && a.Day == today, ct))
            return;

        var day = new UserActivityDay { IdUser = userId, Day = today };
        Context.UserActivityDays.Add(day);
        try
        {
            await Context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Another session of the same user wrote the day first: it is recorded either way.
            Context.Entry(day).State = EntityState.Detached;
        }
    }

    private async Task<List<string>> EnsureSiteRoleAsync(User entity, CancellationToken ct)
    {
        var codes = await CallerAuth.LoadSiteRoleCodesAsync(Context, entity.Id, ct);
        if (codes.Count > 0)
            return codes;

        await ReplaceSiteRoleAsync(entity.Id, SiteRoleCodes.Member, ct);
        return [SiteRoleCodes.Member];
    }

    private async Task ReplaceSiteRoleAsync(int userId, string code, CancellationToken ct)
    {
        var role = await Context.SiteRoles.FirstOrDefaultAsync(r => r.Code == code, ct)
            ?? throw new InternalServerErrorException("ROLE_MISSING", $"Site role {code} is not seeded");

        var existing = await Context.UserSiteRoles.Where(r => r.IdUser == userId).ToListAsync(ct);
        Context.UserSiteRoles.RemoveRange(existing);
        Context.UserSiteRoles.Add(new UserSiteRole { IdUser = userId, IdSiteRole = role.Id });
        await Context.SaveChangesAsync(ct);
    }

    private async Task<SessionUserDto> ToSessionAsync(
        User user,
        IReadOnlyList<string> siteRoles,
        Banned? mute,
        CancellationToken ct)
    {
        var gameRoles = await Context.UserGameRoles.AsNoTracking()
            .Where(r => r.IdUser == user.Id)
            .Select(r => new GameRoleAssignmentDto
            {
                GameUrlValue = r.IdGameRoleNavigation.IdGameNavigation.UrlValue,
                Code = r.IdGameRoleNavigation.Code,
            })
            .ToListAsync(ct);
        var account = await Context.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == user.IdKeycloak, ct);

        return new SessionUserDto
        {
            Id = user.Id,
            PublicId = user.PublicId,
            Nickname = user.Nickname,
            Discriminator = user.Discriminator,
            AvatarUrl = user.AvatarUrl,
            Mail = user.Mail,
            LastConnection = user.LastConnection,
            IdKeycloak = user.IdKeycloak,
            SiteRoles = siteRoles,
            GameRoles = gameRoles,
            ActiveMute = mute is { EndDate: { } end }
                ? new ActiveMuteDto { Reason = mute.Entitled, Rule = mute.Rule, EndDate = end }
                : null,
            TermsRequired = TermsPolicy.TermsRequired(account),
            AgeRequired = TermsPolicy.AgeRequired(account),
        };
    }

    private static StaffUserDto ToStaffUser(User user) => new()
    {
        Id = user.Id,
        PublicId = user.PublicId,
        Nickname = user.Nickname,
        Discriminator = user.Discriminator,
        AvatarUrl = user.AvatarUrl,
        LastConnection = user.LastConnection,
        SiteRoles = user.UserSiteRoles.Select(r => r.IdSiteRoleNavigation.Code).ToList(),
        GameRoles = user.UserGameRoles.Select(r => new GameRoleAssignmentDto
        {
            GameUrlValue = r.IdGameRoleNavigation.IdGameNavigation.UrlValue,
            Code = r.IdGameRoleNavigation.Code,
        }).ToList(),
        Sanction = CallerAuth.ActiveSanctionLabel(user.BannedIdUserBanNavigations),
    };

    private string GetRandomAvatar()
    {
        lock (Random)
            return _appSettings.AvatarSettings.UrlOf(Random.Next(_appSettings.AvatarSettings.MinRangeAvatarId, _appSettings.AvatarSettings.MaxRangeAvatarId + 1));
    }
}
