using Microsoft.AspNetCore.Identity;

namespace Platform.Database.Models;

/// <summary>
/// Sign-in identity managed by ASP.NET Identity. Its id is the <c>sub</c> of the access tokens and the
/// <see cref="User.IdKeycloak"/> of the player profile.
/// </summary>
public class Account : IdentityUser<Guid>
{
    /// <summary>Version of the terms the player accepted last. Null before the site asked.</summary>
    public int? TermsVersion { get; set; }

    public DateTime? TermsAcceptedAt { get; set; }

    /// <summary>When the player proved to be old enough. The birth date itself is never stored.</summary>
    public DateTime? AgeConfirmedAt { get; set; }
}
