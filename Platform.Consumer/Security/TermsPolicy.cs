using GamersCommunity.Core.Exceptions;
using Platform.Database.Models;

namespace Platform.Consumer.Security;

/// <summary>
/// What a player must confirm to hold an account: the terms in force and the minimum age.
/// </summary>
public static class TermsPolicy
{
    /// <summary>
    /// Raise it with the texts of the shell (<c>LEGAL_VERSION</c>) when a change must be accepted again.
    /// </summary>
    public const int CurrentVersion = 1;

    public const int MinimumAge = 15;

    private const int MaximumAge = 120;

    public static bool TermsRequired(Account? account) => account?.TermsVersion != CurrentVersion;

    public static bool AgeRequired(Account? account) => account?.AgeConfirmedAt is null;

    /// <summary>
    /// Checks what the player typed and marks the account. The caller saves it.
    /// </summary>
    /// <param name="account">Account to mark.</param>
    /// <param name="termsVersion">Version shown to the player.</param>
    /// <param name="birthDate">Forgotten once checked. Not needed when the age is already confirmed.</param>
    /// <exception cref="BadRequestException"><c>TERMS_REQUIRED</c> or <c>BIRTH_DATE_MANDATORY</c>.</exception>
    /// <exception cref="ForbiddenException"><c>UNDER_AGE</c>.</exception>
    public static void Accept(Account account, int? termsVersion, DateOnly? birthDate)
    {
        var now = DateTime.UtcNow;
        if (AgeRequired(account))
        {
            EnsureOldEnough(birthDate, DateOnly.FromDateTime(now));
            account.AgeConfirmedAt = now;
        }

        if (termsVersion != CurrentVersion)
            throw new BadRequestException("TERMS_REQUIRED", "The current terms must be accepted");

        account.TermsVersion = CurrentVersion;
        account.TermsAcceptedAt = now;
    }

    private static void EnsureOldEnough(DateOnly? birthDate, DateOnly today)
    {
        if (birthDate is not { } born || born > today || born < today.AddYears(-MaximumAge))
            throw new BadRequestException("BIRTH_DATE_MANDATORY", "A valid birth date is mandatory");

        if (born > today.AddYears(-MinimumAge))
            throw new ForbiddenException("UNDER_AGE", $"An account requires to be at least {MinimumAge}");
    }
}
