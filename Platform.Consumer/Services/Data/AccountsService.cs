using System.Security.Cryptography;
using System.Text;
using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using GamersCommunity.Core.Serialization;
using GamersCommunity.Core.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Platform.Consumer.Models;
using Platform.Consumer.Security;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Consumer.Services.Data;

/// <summary>
/// Accounts, passwords and sessions. Bus-only: the Gateway calls it from <c>/api/auth/*</c> and signs the
/// access tokens, so it must never be declared as a Gateway resource.
/// </summary>
public class AccountsService(
    GamersCommunityDbContext context,
    UserManager<Account> accounts,
    AccountEraser eraser,
    EmailFingerprint fingerprints) : IBusService
{
    private const string GoogleProvider = "Google";
    private const int MaxEmailLength = 255;
    private const int MaxPasswordLength = 128;
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(30);

    BusServiceTypeEnum IBusService.Type => BusServiceTypeEnum.DATA;

    public string Resource => "Accounts";

    public async Task<string> HandleAsync(BusMessage message, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(message.Data))
            throw new BadRequestException("DATA_MANDATORY", "Data mandatory");

        switch (message.Action.ToUpperInvariant())
        {
            case "REGISTER":
                return JsonSafe.Serialize(await RegisterAsync(ConsumerParamParser.ToObject<AccountRegisterRequest>(message.Data), ct));
            case "LOGIN":
                return JsonSafe.Serialize(await LoginAsync(ConsumerParamParser.ToObject<AccountCredentialsRequest>(message.Data), ct));
            case "GOOGLE":
                return JsonSafe.Serialize(await GoogleAsync(ConsumerParamParser.ToObject<AccountGoogleRequest>(message.Data), ct));
            case "REFRESH":
                return JsonSafe.Serialize(await RefreshAsync(ConsumerParamParser.ToObject<AccountSessionRequest>(message.Data), ct));
            case "LOGOUT":
                return JsonSafe.Serialize(await LogoutAsync(ConsumerParamParser.ToObject<AccountSessionRequest>(message.Data), ct));
            case "DELETE":
                await DeleteAsync(ConsumerParamParser.ToObject<AccountDeleteRequest>(message.Data), ct);
                return JsonSafe.Serialize(true);
            default:
                throw new InternalServerErrorException("ACTION_NOT_IMPLEMENTED", $"Action {message.Action} not implemented");
        }
    }

    private static string Hash(string refreshToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));

    private static void EnsureCreated(IdentityResult result)
    {
        if (result.Succeeded)
            return;

        var code = result.Errors.First().Code switch
        {
            nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName) => "EMAIL_TAKEN",
            nameof(IdentityErrorDescriber.InvalidEmail) or nameof(IdentityErrorDescriber.InvalidUserName) => "INVALID_EMAIL",
            _ => "INVALID_PASSWORD",
        };
        throw new BadRequestException(code, string.Join(" ", result.Errors.Select(e => e.Description)));
    }

    private async Task<AccountSessionDto> RegisterAsync(AccountRegisterRequest request, CancellationToken ct)
    {
        var email = RequireEmail(request.Email);
        if (string.IsNullOrEmpty(request.Password) || request.Password.Length > MaxPasswordLength)
            throw new BadRequestException("INVALID_PASSWORD", $"Password must have 1 to {MaxPasswordLength} characters.");

        await EnsureNotBannedAsync(email, ct);
        var account = new Account { Id = Guid.NewGuid(), UserName = email, Email = email };
        TermsPolicy.Accept(account, request.TermsVersion, request.BirthDate);
        EnsureCreated(await accounts.CreateAsync(account, request.Password));
        return await OpenSessionAsync(account, ct);
    }

    private async Task<AccountSessionDto> LoginAsync(AccountCredentialsRequest request, CancellationToken ct)
    {
        var account = await accounts.FindByEmailAsync(RequireEmail(request.Email))
            ?? throw new UnauthorizedException("INVALID_CREDENTIALS", "Wrong email or password.");

        await CheckPasswordAsync(account, request.Password);
        return await OpenSessionAsync(account, ct);
    }

    private async Task<AccountSessionDto> GoogleAsync(AccountGoogleRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Subject))
            throw new BadRequestException("INVALID_GOOGLE_ACCOUNT", "Google subject mandatory.");

        var account = await accounts.FindByLoginAsync(GoogleProvider, request.Subject);
        if (account is not null)
            return await OpenSessionAsync(account, ct);

        var email = RequireEmail(request.Email);
        if (!request.EmailVerified)
            throw new BadRequestException("INVALID_GOOGLE_ACCOUNT", "The email of this Google account is not verified.");

        account = await accounts.FindByEmailAsync(email);
        if (account is null)
        {
            await EnsureNotBannedAsync(email, ct);

            // The Google button does not know beforehand that it creates an account: the front asks, then sends again.
            if (request.BirthDate is null || request.TermsVersion is null)
                throw new BadRequestException("SIGNUP_REQUIRED", "Birth date and terms are required to create the account.");

            account = new Account { Id = Guid.NewGuid(), UserName = email, Email = email, EmailConfirmed = true };
            TermsPolicy.Accept(account, request.TermsVersion, request.BirthDate);
            EnsureCreated(await accounts.CreateAsync(account));
        }
        else
        {
            // Nobody proved they own the address when the account was registered, so a matching email is not
            // enough: whoever links both must know the password.
            if (string.IsNullOrEmpty(request.Password))
                throw new BadRequestException("GOOGLE_LINK_REQUIRED", "An account already uses this email: its password is required.");

            await CheckPasswordAsync(account, request.Password);
        }

        EnsureCreated(await accounts.AddLoginAsync(account, new UserLoginInfo(GoogleProvider, request.Subject, GoogleProvider)));
        return await OpenSessionAsync(account, ct);
    }

    /// <summary>
    /// Extends a session. The token is not rotated: every tab shares the cookie, and two of them refreshing at
    /// the same time would otherwise sign the player out.
    /// </summary>
    private async Task<AccountSessionDto> RefreshAsync(AccountSessionRequest request, CancellationToken ct)
    {
        var token = request.RefreshToken ?? "";
        var hash = Hash(token);
        var now = DateTime.UtcNow;
        var session = await context.AccountSessions
            .Include(s => s.IdAccountNavigation)
            .FirstOrDefaultAsync(s => s.TokenHash == hash && s.ExpirationDate > now, ct)
            ?? throw new UnauthorizedException("SESSION_EXPIRED", "The session has expired.");

        session.ExpirationDate = now.Add(SessionLifetime);
        await context.SaveChangesAsync(ct);
        return ToDto(session.IdAccountNavigation, token, session.ExpirationDate);
    }

    private async Task<bool> LogoutAsync(AccountSessionRequest request, CancellationToken ct)
    {
        var hash = Hash(request.RefreshToken ?? "");
        context.AccountSessions.RemoveRange(await context.AccountSessions.Where(s => s.TokenHash == hash).ToListAsync(ct));
        return await context.SaveChangesAsync(ct) > 0;
    }

    /// <summary>
    /// Deletes the account at once. An access token is not enough: it may be a tab left open on a shared computer.
    /// </summary>
    private async Task DeleteAsync(AccountDeleteRequest request, CancellationToken ct)
    {
        var account = await accounts.FindByIdAsync(request.AccountId.ToString())
            ?? throw new UnauthorizedException("SESSION_EXPIRED", "The session has expired.");

        if (string.IsNullOrEmpty(request.GoogleSubject))
        {
            await CheckPasswordAsync(account, request.Password);
        }
        else if ((await accounts.FindByLoginAsync(GoogleProvider, request.GoogleSubject))?.Id != account.Id)
        {
            throw new BadRequestException("INVALID_GOOGLE_ACCOUNT", "This Google account is not the one of this player.");
        }

        await eraser.EraseAsync(account, ct);
    }

    /// <summary>
    /// Deleting a banned account does not lift the ban.
    /// </summary>
    private async Task EnsureNotBannedAsync(string email, CancellationToken ct)
    {
        var fingerprint = fingerprints.Of(email);
        var now = DateTime.UtcNow;
        if (await context.BannedEmails.AnyAsync(b => b.Fingerprint == fingerprint && (b.EndDate == null || b.EndDate > now), ct))
            throw new ForbiddenException("EMAIL_BANNED", "This email belongs to a banned player.");
    }

    private async Task CheckPasswordAsync(Account account, string? password)
    {
        if (await accounts.IsLockedOutAsync(account))
            throw new UnauthorizedException("ACCOUNT_LOCKED", "Too many attempts. Try again in a few minutes.");

        if (string.IsNullOrEmpty(password)
            || password.Length > MaxPasswordLength
            || !await accounts.CheckPasswordAsync(account, password))
        {
            await accounts.AccessFailedAsync(account);
            throw new UnauthorizedException("INVALID_CREDENTIALS", "Wrong email or password.");
        }

        await accounts.ResetAccessFailedCountAsync(account);
    }

    private async Task<AccountSessionDto> OpenSessionAsync(Account account, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var session = new AccountSession
        {
            Id = Guid.NewGuid(),
            IdAccount = account.Id,
            TokenHash = Hash(token),
            CreationDate = now,
            ExpirationDate = now.Add(SessionLifetime),
        };

        context.AccountSessions.RemoveRange(
            await context.AccountSessions.Where(s => s.IdAccount == account.Id && s.ExpirationDate <= now).ToListAsync(ct));
        context.AccountSessions.Add(session);
        await context.SaveChangesAsync(ct);
        return ToDto(account, token, session.ExpirationDate);
    }

    private static AccountSessionDto ToDto(Account account, string refreshToken, DateTime expirationDate) => new()
    {
        AccountId = account.Id,
        Email = account.Email ?? "",
        RefreshToken = refreshToken,
        ExpirationDate = expirationDate,
    };

    private static string RequireEmail(string? email)
    {
        var trimmed = email?.Trim() ?? "";
        return trimmed.Length is > 0 and <= MaxEmailLength
            ? trimmed
            : throw new BadRequestException("INVALID_EMAIL", $"Email must have 1 to {MaxEmailLength} characters.");
    }
}
