using GamersCommunity.Core.Enums;
using GamersCommunity.Core.Exceptions;
using GamersCommunity.Core.Rabbit;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using Platform.Consumer.Models;
using Platform.Consumer.Security;
using Platform.Consumer.Services.Data;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Tests.Services.Data;

public sealed class AccountsServiceTests : IDisposable
{
    private const string Email = "frodo@example.test";
    private const string Password = "my-precious";

    private readonly ServiceProvider _services;
    private readonly GamersCommunityDbContext _context;
    private readonly AccountsService _service;

    public AccountsServiceTests()
    {
        var database = Guid.NewGuid().ToString();
        _services = new ServiceCollection()
            .AddLogging()
            .AddDbContext<GamersCommunityDbContext>(o => o.UseInMemoryDatabase(database), ServiceLifetime.Singleton)
            .AddAccountIdentity()
            .BuildServiceProvider();
        _context = _services.GetRequiredService<GamersCommunityDbContext>();
        _service = new AccountsService(_context, _services.GetRequiredService<UserManager<Account>>());
    }

    public void Dispose() => _services.Dispose();

    [Fact]
    public async Task Registered_player_signs_in_whatever_the_case_of_the_email()
    {
        var registered = await SendAsync("Register", new { Email, Password });
        var signedIn = await SendAsync("Login", new { Email = " FRODO@example.test ", Password });

        Assert.Equal(registered.AccountId, signedIn.AccountId);
        Assert.Equal(Email, signedIn.Email);
        Assert.NotEqual(registered.RefreshToken, signedIn.RefreshToken);
    }

    [Fact]
    public async Task Secrets_are_stored_hashed()
    {
        var session = await SendAsync("Register", new { Email, Password });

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
        await SendAsync("Register", new { Email, Password });

        await RefusedAsync<BadRequestException>(code, "Register", new { Email = email, Password = password });
    }

    [Fact]
    public async Task Email_and_password_lengths_are_bounded()
    {
        await RefusedAsync<BadRequestException>("INVALID_EMAIL", "Login", new { Email = new string('a', 256), Password });
        await RefusedAsync<BadRequestException>("INVALID_PASSWORD", "Register", new { Email, Password = new string('a', 129) });
    }

    [Fact]
    public async Task Login_answers_the_same_for_a_wrong_password_and_an_unknown_email()
    {
        await SendAsync("Register", new { Email, Password });

        await RefusedAsync<UnauthorizedException>("INVALID_CREDENTIALS", "Login", new { Email, Password = "wrong-password" });
        await RefusedAsync<UnauthorizedException>("INVALID_CREDENTIALS", "Login", new { Email = "sauron@example.test", Password });
    }

    [Fact]
    public async Task Account_is_locked_after_repeated_failures()
    {
        await SendAsync("Register", new { Email, Password });
        for (var i = 0; i < 5; i++)
            await RefusedAsync<UnauthorizedException>("INVALID_CREDENTIALS", "Login", new { Email, Password = "wrong-password" });

        await RefusedAsync<UnauthorizedException>("ACCOUNT_LOCKED", "Login", new { Email, Password });
    }

    [Fact]
    public async Task Refresh_extends_the_session_until_the_logout()
    {
        var opened = await SendAsync("Register", new { Email, Password });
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
        var opened = await SendAsync("Register", new { Email, Password });
        (await _context.AccountSessions.SingleAsync()).ExpirationDate = DateTime.UtcNow.AddSeconds(-1);
        await _context.SaveChangesAsync();

        await RefusedAsync<UnauthorizedException>("SESSION_EXPIRED", "Refresh", new { opened.RefreshToken });
        await SendAsync("Login", new { Email, Password });

        Assert.Equal(1, await _context.AccountSessions.CountAsync());
    }

    [Fact]
    public async Task Google_account_is_recognized_by_its_subject()
    {
        var first = await SendAsync("Google", new { Subject = "g-1", Email, EmailVerified = true });
        var renamed = await SendAsync("Google", new { Subject = "g-1", Email = "baggins@example.test", EmailVerified = true });

        Assert.Equal(first.AccountId, renamed.AccountId);
        Assert.Equal(1, await _context.Accounts.CountAsync());
    }

    [Fact]
    public async Task Google_account_has_no_password_to_guess()
    {
        await SendAsync("Google", new { Subject = "g-1", Email, EmailVerified = true });

        await RefusedAsync<UnauthorizedException>("INVALID_CREDENTIALS", "Login", new { Email, Password });
    }

    [Fact]
    public async Task Google_needs_a_verified_email() =>
        await RefusedAsync<BadRequestException>("INVALID_GOOGLE_ACCOUNT", "Google", new { Subject = "g-1", Email, EmailVerified = false });

    [Fact]
    public async Task Google_never_takes_over_an_account_without_its_password()
    {
        var registered = await SendAsync("Register", new { Email, Password });

        await RefusedAsync<BadRequestException>("GOOGLE_LINK_REQUIRED", "Google", new { Subject = "g-1", Email, EmailVerified = true });
        await RefusedAsync<UnauthorizedException>(
            "INVALID_CREDENTIALS", "Google", new { Subject = "g-1", Email, EmailVerified = true, Password = "wrong-password" });

        var linked = await SendAsync("Google", new { Subject = "g-1", Email, EmailVerified = true, Password });
        var signedIn = await SendAsync("Google", new { Subject = "g-1", Email, EmailVerified = true });
        Assert.Equal(registered.AccountId, linked.AccountId);
        Assert.Equal(registered.AccountId, signedIn.AccountId);
    }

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
