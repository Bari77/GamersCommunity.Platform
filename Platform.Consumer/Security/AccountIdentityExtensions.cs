using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Platform.Database.Context;
using Platform.Database.Models;

namespace Platform.Consumer.Security;

public static class AccountIdentityExtensions
{
    /// <summary>
    /// Registers ASP.NET Identity for <see cref="Account"/>. Site roles stay in <c>UserSiteRoles</c>.
    /// </summary>
    public static IServiceCollection AddAccountIdentity(this IServiceCollection services)
    {
        services.AddIdentityCore<Account>(options =>
            {
                options.User.RequireUniqueEmail = true;

                // The user name is the email, whose characters the default list does not all accept.
                options.User.AllowedUserNameCharacters = "";
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
            })
            .AddUserStore<UserOnlyStore<Account, GamersCommunityDbContext, Guid>>();
        return services;
    }
}
