using Microsoft.AspNetCore.Identity;

namespace Platform.Database.Models;

/// <summary>
/// Sign-in identity managed by ASP.NET Identity. Its id is the <c>sub</c> of the access tokens and the
/// <see cref="User.IdKeycloak"/> of the player profile.
/// </summary>
public class Account : IdentityUser<Guid>
{
}
