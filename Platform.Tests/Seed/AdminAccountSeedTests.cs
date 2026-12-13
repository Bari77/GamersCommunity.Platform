using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Platform.Consumer.Security;
using Platform.Database.Context;
using Platform.Database.Models;
using Platform.Database.Seed;

namespace Platform.Tests.Seed;

public sealed class AdminAccountSeedTests : IDisposable
{
    private const string Password = "throwaway-admin";

    private readonly ServiceProvider _services;
    private readonly GamersCommunityDbContext _context;
    private readonly UserManager<Account> _accounts;

    public AdminAccountSeedTests()
    {
        var database = Guid.NewGuid().ToString();
        _services = new ServiceCollection()
            .AddLogging()
            .AddDbContext<GamersCommunityDbContext>(o => o.UseInMemoryDatabase(database), ServiceLifetime.Singleton)
            .AddAccountIdentity()
            .BuildServiceProvider();
        _context = _services.GetRequiredService<GamersCommunityDbContext>();
        _accounts = _services.GetRequiredService<UserManager<Account>>();
        _context.SiteRoles.AddRange(new SiteRole { Id = 1, Code = "admin" }, new SiteRole { Id = 3, Code = "member" });
        _context.SaveChanges();
    }

    public void Dispose() => _services.Dispose();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Nothing_is_created_without_a_password(string? password)
    {
        await SeedAsync(password);

        Assert.Empty(_context.Accounts);
        Assert.Empty(_context.Users);
    }

    [Fact]
    public async Task Creates_the_administrator_once_and_keeps_its_password()
    {
        await SeedAsync(Password);
        await SeedAsync("another-password");

        var account = await _context.Accounts.SingleAsync();
        Assert.True(await _accounts.CheckPasswordAsync(account, Password));
        await AssertAdministratorAsync(account);
    }

    [Fact]
    public async Task Takes_over_the_profile_left_by_authentik()
    {
        var identifier = Guid.NewGuid();
        _context.Users.Add(new User
        {
            Nickname = "Bari",
            Discriminator = "0001",
            AvatarUrl = "",
            Mail = AdminAccountSeed.Email,
            IdKeycloak = identifier,
            UserSiteRoles = [new UserSiteRole { IdSiteRole = 3 }],
        });
        await _context.SaveChangesAsync();

        await SeedAsync(Password);

        Assert.Equal("Bari", (await _context.Users.SingleAsync()).Nickname);
        var account = await _context.Accounts.SingleAsync();
        Assert.Equal(identifier, account.Id);
        await AssertAdministratorAsync(account);
    }

    [Fact]
    public async Task Never_promotes_an_account_registered_by_a_visitor()
    {
        await _accounts.CreateAsync(
            new Account { Id = Guid.NewGuid(), UserName = AdminAccountSeed.Email, Email = AdminAccountSeed.Email }, "visitor-password");

        await SeedAsync(Password);

        Assert.Empty(_context.UserSiteRoles);
    }

    [Fact]
    public async Task Refuses_a_weak_password_then_accepts_a_better_one()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => SeedAsync("admin"));

        await SeedAsync(Password);

        await AssertAdministratorAsync(await _context.Accounts.SingleAsync());
    }

    private Task SeedAsync(string? password) =>
        AdminAccountSeed.EnsureAsync(_context, _accounts, password, "https://example.test/1.png", NullLogger.Instance);

    private async Task AssertAdministratorAsync(Account account)
    {
        var user = await _context.Users.Include(u => u.UserSiteRoles).SingleAsync();
        Assert.Equal(account.Id, user.IdKeycloak);
        Assert.Equal(1, Assert.Single(user.UserSiteRoles).IdSiteRole);
    }
}
