namespace Platform.Consumer.Models;

public sealed class SessionUserDto
{
    public int Id { get; init; }
    public Guid PublicId { get; init; }
    public string Nickname { get; init; } = "";
    public string Discriminator { get; init; } = "";
    public string AvatarUrl { get; init; } = "";
    public string? Mail { get; init; }
    public DateTime? LastConnection { get; init; }
    public Guid IdKeycloak { get; init; }
    public IReadOnlyList<string> SiteRoles { get; init; } = [];
    public IReadOnlyList<GameRoleAssignmentDto> GameRoles { get; init; } = [];
    public ActiveMuteDto? ActiveMute { get; init; }

    /// <summary>
    /// The terms changed since the player accepted them, or were never shown.
    /// </summary>
    public bool TermsRequired { get; init; }

    /// <summary>
    /// The account is older than the age check: the birth date is asked with the terms.
    /// </summary>
    public bool AgeRequired { get; init; }
}
