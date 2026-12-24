using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Events;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Outbox;
using GamersCommunity.Core.Rabbit;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using Newtonsoft.Json;
using Platform.Consumer.Configuration;
using Platform.Consumer.Models;
using Platform.Consumer.Security;
using Platform.Consumer.Services;
using Platform.Consumer.Services.Data;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Tests.Services.Data;

public sealed class AccountsServiceTests : IDisposable
{
    private const string Email = "frodo@example.test";
    private const string Password = "my-precious";
    private const string BirthDate = "2000-09-22";
    private const int TermsVersion = TermsPolicy.CurrentVersion;

    private readonly ServiceProvider _services;
    private readonly GamersCommunityDbContext _context;
    private readonly AccountsService _service;
    private readonly Mock<IOutbox> _outbox = new();

    public AccountsServiceTests()
    {
        var database = Guid.NewGuid().ToString();
        _services = new ServiceCollection()
            .AddLogging()
            .AddDbContext<GamersCommunityDbContext>(o => o.UseInMemoryDatabase(database), ServiceLifetime.Singleton)
            .AddAccountIdentity()
            .BuildServiceProvider();
        _context = _services.GetRequiredService<GamersCommunityDbContext>();
        var fingerprints = new EmailFingerprint(Options.Create(new MessageEncryptionSettings { Key = Convert.ToBase64String(new byte[32]) }));
        _service = new AccountsService(
            _context,
            _services.GetRequiredService<UserManager<Account>>(),
            new AccountEraser(_context, _outbox.Object, fingerprints, TimeProvider.System),
            fingerprints);
    }

    public void Dispose() => _services.Dispose();

    [Fact]
    public async Task Registered_player_signs_in_whatever_the_case_of_the_email()
    {
        var registered = await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion });
        var signedIn = await SendAsync("Login", new { Email = " FRODO@example.test ", Password });

        Assert.Equal(registered.AccountId, signedIn.AccountId);
        Assert.Equal(Email, signedIn.Email);
        Assert.NotEqual(registered.RefreshToken, signedIn.RefreshToken);
    }

    [Fact]
    public async Task Secrets_are_stored_hashed()
    {
        var session = await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion });

        Assert.DoesNotContain(Password, (await _context.Accounts.SingleAsync()).PasswordHash);
        Assert.NotEqual(session.RefreshToken, (await _context.AccountSessions.SingleAsync()).TokenHash);
    }

    [Theory]
    [InlineData(Email, Password, "EMAIL_TAKEN")]
    [InlineData("not-an-email", Password, "INVALID_EMAIL")]
    [InlineData("", Password, "INVALID_EMAIL")]
    [InlineData("sam@example.test", "short", "INVALID_PASSWORD")]
    [InlineData("sam@example.test", "", "INVALID_PASSWORD")]
    public async Task Register_refuses(string email, string password, string code)
    {
        await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion });

        await RefusedAsync<BadRequestException>(code, "Register", new { Email = email, Password = password, BirthDate, TermsVersion });
    }

    [Fact]
    public async Task Register_keeps_the_acceptance_and_not_the_birth_date()
    {
        await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion });

        var account = await _context.Accounts.SingleAsync();
        Assert.Equal(TermsVersion, account.TermsVersion);
        Assert.NotNull(account.TermsAcceptedAt);
        Assert.NotNull(account.AgeConfirmedAt);
        Assert.DoesNotContain(typeof(Account).GetProperties(), p => p.Name.Contains("Birth", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Fifteen_years_old_on_the_day_is_enough_and_a_day_less_is_not()
    {
        var birthday = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-TermsPolicy.MinimumAge);

        await RefusedAsync<ForbiddenException>("UNDER_AGE", "Register", new { Email, Password, BirthDate = Text(birthday.AddDays(1)), TermsVersion });
        Assert.Empty(_context.Accounts);
        await SendAsync("Register", new { Email, Password, BirthDate = Text(birthday), TermsVersion });

        static string Text(DateOnly date) => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    }

    [Fact]
    public async Task Register_needs_the_current_terms_and_a_real_birth_date()
    {
        await RefusedAsync<BadRequestException>("TERMS_REQUIRED", "Register", new { Email, Password, BirthDate });
        await RefusedAsync<BadRequestException>("TERMS_REQUIRED", "Register", new { Email, Password, BirthDate, TermsVersion = TermsVersion + 1 });
        await RefusedAsync<BadRequestException>("BIRTH_DATE_MANDATORY", "Register", new { Email, Password, TermsVersion });
        await RefusedAsync<BadRequestException>("BIRTH_DATE_MANDATORY", "Register", new { Email, Password, BirthDate = "1801-01-01", TermsVersion });
        await RefusedAsync<BadRequestException>("BIRTH_DATE_MANDATORY", "Register", new { Email, Password, BirthDate = "2999-01-01", TermsVersion });
        Assert.Empty(_context.Accounts);
    }

    [Fact]
    public async Task Google_asks_the_birth_date_and_the_terms_before_creating_an_account()
    {
        await RefusedAsync<BadRequestException>("SIGNUP_REQUIRED", "Google", new { Subject = "g-1", Email, EmailVerified = true });
        await RefusedAsync<ForbiddenException>(
            "UNDER_AGE", "Google", new { Subject = "g-1", Email, EmailVerified = true, BirthDate = DateTime.UtcNow.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), TermsVersion });
        Assert.Empty(_context.Accounts);

        await SendAsync("Google", new { Subject = "g-1", Email, EmailVerified = true, BirthDate, TermsVersion });
        Assert.Equal(TermsVersion, (await _context.Accounts.SingleAsync()).TermsVersion);
        await SendAsync("Google", new { Subject = "g-1", Email, EmailVerified = true });
    }

    [Fact]
    public async Task Email_and_password_lengths_are_bounded()
    {
        await RefusedAsync<BadRequestException>("INVALID_EMAIL", "Login", new { Email = new string('a', 256), Password });
        await RefusedAsync<BadRequestException>("INVALID_PASSWORD", "Register", new { Email, Password = new string('a', 129), BirthDate, TermsVersion });
    }

    [Fact]
    public async Task Login_answers_the_same_for_a_wrong_password_and_an_unknown_email()
    {
        await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion });

        await RefusedAsync<UnauthorizedException>("INVALID_CREDENTIALS", "Login", new { Email, Password = "wrong-password" });
        await RefusedAsync<UnauthorizedException>("INVALID_CREDENTIALS", "Login", new { Email = "sauron@example.test", Password });
    }

    [Fact]
    public async Task Account_is_locked_after_repeated_failures()
    {
        await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion });
        for (var i = 0; i < 5; i++)
            await RefusedAsync<UnauthorizedException>("INVALID_CREDENTIALS", "Login", new { Email, Password = "wrong-password" });

        await RefusedAsync<UnauthorizedException>("ACCOUNT_LOCKED", "Login", new { Email, Password });
    }

    [Fact]
    public async Task Refresh_extends_the_session_until_the_logout()
    {
        var opened = await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion });
        (await _context.AccountSessions.SingleAsync()).ExpirationDate = DateTime.UtcNow.AddDays(1);
        await _context.SaveChangesAsync();

        var refreshed = await SendAsync("Refresh", new { opened.RefreshToken });
        Assert.Equal(opened.AccountId, refreshed.AccountId);
        Assert.True(refreshed.ExpirationDate > DateTime.UtcNow.AddDays(29));

        await HandleAsync("Logout", new { opened.RefreshToken });
        await RefusedAsync<UnauthorizedException>("SESSION_EXPIRED", "Refresh", new { opened.RefreshToken });
    }

    [Fact]
    public async Task Expired_session_is_refused_then_removed_at_the_next_sign_in()
    {
        var opened = await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion });
        (await _context.AccountSessions.SingleAsync()).ExpirationDate = DateTime.UtcNow.AddSeconds(-1);
        await _context.SaveChangesAsync();

        await RefusedAsync<UnauthorizedException>("SESSION_EXPIRED", "Refresh", new { opened.RefreshToken });
        await SendAsync("Login", new { Email, Password });

        Assert.Equal(1, await _context.AccountSessions.CountAsync());
    }

    [Fact]
    public async Task Google_account_is_recognized_by_its_subject()
    {
        var first = await SendAsync("Google", new { Subject = "g-1", Email, EmailVerified = true, BirthDate, TermsVersion });
        var renamed = await SendAsync("Google", new { Subject = "g-1", Email = "baggins@example.test", EmailVerified = true });

        Assert.Equal(first.AccountId, renamed.AccountId);
        Assert.Equal(1, await _context.Accounts.CountAsync());
    }

    [Fact]
    public async Task Google_account_has_no_password_to_guess()
    {
        await SendAsync("Google", new { Subject = "g-1", Email, EmailVerified = true, BirthDate, TermsVersion });

        await RefusedAsync<UnauthorizedException>("INVALID_CREDENTIALS", "Login", new { Email, Password });
    }

    [Fact]
    public async Task Google_needs_a_verified_email() =>
        await RefusedAsync<BadRequestException>("INVALID_GOOGLE_ACCOUNT", "Google", new { Subject = "g-1", Email, EmailVerified = false });

    [Fact]
    public async Task Google_never_takes_over_an_account_without_its_password()
    {
        var registered = await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion });

        await RefusedAsync<BadRequestException>("GOOGLE_LINK_REQUIRED", "Google", new { Subject = "g-1", Email, EmailVerified = true });
        await RefusedAsync<UnauthorizedException>(
            "INVALID_CREDENTIALS", "Google", new { Subject = "g-1", Email, EmailVerified = true, Password = "wrong-password" });

        var linked = await SendAsync("Google", new { Subject = "g-1", Email, EmailVerified = true, Password });
        var signedIn = await SendAsync("Google", new { Subject = "g-1", Email, EmailVerified = true });
        Assert.Equal(registered.AccountId, linked.AccountId);
        Assert.Equal(registered.AccountId, signedIn.AccountId);
    }

    [Fact]
    public async Task Deletion_needs_the_password_and_tells_the_games()
    {
        var accountId = (await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion })).AccountId;
        var user = AddUser(accountId, "Frodo");
        await _context.SaveChangesAsync();

        await RefusedAsync<UnauthorizedException>("INVALID_CREDENTIALS", "Delete", new { accountId, Password = "wrong-password" });
        await RefusedAsync<UnauthorizedException>("INVALID_CREDENTIALS", "Delete", new { accountId });
        await RefusedAsync<BadRequestException>("INVALID_GOOGLE_ACCOUNT", "Delete", new { accountId, GoogleSubject = "g-other" });
        await HandleAsync("Delete", new { accountId, Password });

        Assert.Empty(_context.Accounts);
        Assert.Empty(_context.AccountSessions);
        Assert.Equal(("", "", "", null), (user.Nickname, user.Discriminator, user.AvatarUrl, user.Mail));
        Assert.NotNull(user.DeletedAt);
        Assert.NotEqual(accountId, user.IdKeycloak);
        _outbox.Verify(
            o => o.Add(
                IntegrationExchanges.PlatformEvents,
                It.Is<UserDeletedEvent>(e => e.UserPublicId == user.PublicId && e.AccountId == accountId)),
            Times.Once);
        await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion });
    }

    [Fact]
    public async Task Google_player_deletes_their_account_with_google()
    {
        var accountId = (await SendAsync("Google", new { Subject = "g-1", Email, EmailVerified = true, BirthDate, TermsVersion })).AccountId;

        await HandleAsync("Delete", new { accountId, GoogleSubject = "g-1" });

        Assert.Empty(_context.Accounts);
    }

    [Fact]
    public async Task Messages_stay_and_groups_change_hands()
    {
        var accountId = (await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion })).AccountId;
        var frodo = AddUser(accountId, "Frodo");
        var sam = AddUser(Guid.NewGuid(), "Sam");
        var pippin = AddUser(Guid.NewGuid(), "Pippin");
        await _context.SaveChangesAsync();
        var dm = AddConversation(ConversationKind.Dm, null, frodo, sam);
        var group = AddConversation(ConversationKind.Group, frodo, frodo, sam, pippin);
        var alone = AddConversation(ConversationKind.Group, frodo, frodo);
        var guild = AddConversation(ConversationKind.Guild, frodo, frodo, sam);
        guild.ManagedKey = "game:guild:1";
        AddMessage(dm, frodo, MessageKind.Text);
        AddMessage(group, frodo, MessageKind.MemberJoined);
        AddMessage(alone, frodo, MessageKind.Text);
        await _context.SaveChangesAsync();

        await HandleAsync("Delete", new { accountId, Password });

        Assert.Equal([dm.Id, group.Id, guild.Id], _context.Conversations.Select(c => c.Id).OrderBy(i => i));
        Assert.Equal(dm.Id, (await _context.Messages.SingleAsync()).IdConversation);
        Assert.Equal(2, await _context.ConversationMembers.CountAsync(m => m.IdConversation == dm.Id));
        Assert.Equal(sam.Id, group.IdOwner);
        Assert.Equal(sam.Id, (await _context.ConversationMembers.SingleAsync(m => m.IdConversation == group.Id && m.IsOwner)).IdUser);
        Assert.Null(guild.IdOwner);
        Assert.Equal(sam.Id, (await _context.ConversationMembers.SingleAsync(m => m.IdConversation == guild.Id)).IdUser);
    }

    [Fact]
    public async Task Last_administrator_cannot_leave()
    {
        var accountId = (await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion })).AccountId;
        var admin = AddUser(accountId, "Frodo");
        var role = new SiteRole { Code = SiteRoleCodes.Admin };
        _context.UserSiteRoles.Add(new UserSiteRole { IdUserNavigation = admin, IdSiteRoleNavigation = role });
        await _context.SaveChangesAsync();

        await RefusedAsync<BadRequestException>("LAST_ADMIN", "Delete", new { accountId, Password });

        Assert.Single(_context.Accounts);
    }

    [Fact]
    public async Task Banned_player_cannot_come_back_with_the_same_email()
    {
        var accountId = (await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion })).AccountId;
        var user = AddUser(accountId, "Frodo");
        await _context.SaveChangesAsync();
        _context.Banneds.Add(new Banned
        {
            Kind = SanctionKinds.Ban,
            Entitled = "Spam",
            BeginDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddDays(1),
            IdUserBan = user.Id,
            IdModo = user.Id,
        });
        await _context.SaveChangesAsync();
        await HandleAsync("Delete", new { accountId, Password });

        await RefusedAsync<ForbiddenException>("EMAIL_BANNED", "Register", new { Email = Email.ToUpperInvariant(), Password, BirthDate, TermsVersion });
        await RefusedAsync<ForbiddenException>("EMAIL_BANNED", "Google", new { Subject = "g-1", Email, EmailVerified = true });
        Assert.DoesNotContain("frodo", (await _context.BannedEmails.SingleAsync()).Fingerprint, StringComparison.OrdinalIgnoreCase);

        await DeletedAccountsCleaner.CleanAsync(_context, DateTime.UtcNow.AddMonths(11), CancellationToken.None);
        Assert.Empty(_context.BannedEmails);
        Assert.Single(_context.Banneds);
        await DeletedAccountsCleaner.CleanAsync(_context, DateTime.UtcNow.AddMonths(13), CancellationToken.None);
        Assert.Empty(_context.Banneds);
        await SendAsync("Register", new { Email, Password, BirthDate, TermsVersion });
    }

    private User AddUser(Guid accountId, string nickname)
    {
        var user = new User
        {
            PublicId = Guid.NewGuid(),
            IdKeycloak = accountId,
            Nickname = nickname,
            Discriminator = "0001",
            AvatarUrl = "1.png",
            Mail = Email,
        };
        _context.Users.Add(user);
        return user;
    }

    private Conversation AddConversation(string kind, User? owner, params User[] members)
    {
        var conversation = new Conversation { PublicId = Guid.NewGuid(), Kind = kind, IdOwner = owner?.Id };
        for (var i = 0; i < members.Length; i++)
        {
            conversation.Members.Add(new ConversationMember
            {
                IdUser = members[i].Id,
                JoinedAt = DateTime.UtcNow.AddMinutes(i),
                IsOwner = members[i] == owner,
            });
        }

        _context.Conversations.Add(conversation);
        return conversation;
    }

    private void AddMessage(Conversation conversation, User sender, string kind) => _context.Messages.Add(new Message
    {
        PublicId = Guid.NewGuid(),
        Content = "x",
        Kind = kind,
        IdConversationNavigation = conversation,
        IdSender = sender.Id,
    });

    private async Task<AccountSessionDto> SendAsync(string action, object data) =>
        JsonConvert.DeserializeObject<AccountSessionDto>(await HandleAsync(action, data))!;

    private async Task RefusedAsync<TException>(string code, string action, object data)
        where TException : AppException =>
        Assert.Equal(code, (await Assert.ThrowsAsync<TException>(() => HandleAsync(action, data))).Code);

    private Task<string> HandleAsync(string action, object data) => _service.HandleAsync(new BusMessage
    {
        Type = BusServiceTypeEnum.DATA,
        Resource = "Accounts",
        Action = action,
        Data = JsonConvert.SerializeObject(data),
    });
}
