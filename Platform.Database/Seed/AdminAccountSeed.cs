using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Database.Seed;

/// <summary>
/// Creates the first administrator of the site. The password comes from the <c>ADMIN_PASSWORD</c> environment
/// variable; without it nothing is created. An existing account keeps its password and its roles.
/// </summary>
public static class AdminAccountSeed
{
    public const string PasswordVariable = "ADMIN_PASSWORD";
    public const string Email = "admin@gamerscommunity.local";
    private const string AdminRole = "admin";

    public static async Task EnsureAsync(
        GamersCommunityDbContext db,
        UserManager<Account> accounts,
        string? password,
        string avatarUrl,
        ILogger logger,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("{Variable} is not set: the administrator account is not seeded.", PasswordVariable);
            return;
        }

        var account = await accounts.FindByEmailAsync(Email);

        // Seeded accounts are confirmed. An unconfirmed one was registered by a visitor and must not become administrator.
        if (account is { EmailConfirmed: false })
        {
            logger.LogError("{Email} was registered by a visitor: the administrator account is not seeded.", Email);
            return;
        }

        if (account is not null && await db.Users.AnyAsync(u => u.IdKeycloak == account.Id, ct))
            return;

        // A profile may remain from the time this address was an Authentik account. It keeps its identifier, which
        // the games know too.
        var user = await db.Users.Include(u => u.UserSiteRoles).FirstOrDefaultAsync(u => u.Mail == Email, ct);
        if (user is null)
        {
            var now = DateTime.UtcNow;
            user = new User
            {
                IdKeycloak = Guid.NewGuid(),
                Nickname = "Admin",
                Discriminator = "0000",
                AvatarUrl = avatarUrl,
                Mail = Email,
                CreationDate = now,
                ModificationDate = now,
            };
            db.Users.Add(user);
        }

        user.IdKeycloak = account?.Id ?? user.IdKeycloak;
        user.UserSiteRoles.Clear();
        user.UserSiteRoles.Add(new UserSiteRole
        {
            IdSiteRoleNavigation = await db.SiteRoles.FirstAsync(r => r.Code == AdminRole, ct),
        });
        await db.SaveChangesAsync(ct);

        // Created last: as long as the account is missing, the next start tries again.
        if (account is null)
        {
            account = new Account { Id = user.IdKeycloak, UserName = Email, Email = Email, EmailConfirmed = true };
            var result = await accounts.CreateAsync(account, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"{PasswordVariable} was refused: {string.Join(" ", result.Errors.Select(e => e.Description))}");
            }
        }

        logger.LogInformation("Administrator account {Email} seeded.", Email);
    }
}
