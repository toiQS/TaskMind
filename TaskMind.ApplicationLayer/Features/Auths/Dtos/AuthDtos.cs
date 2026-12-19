namespace TaskMind.ApplicationLayer.Features.Auths.Dtos;

/// <summary>Authenticated account details and access and refresh token expirations.</summary>
public sealed class LoginResultDto
{
    /// <summary>Identifier of the authenticated account.</summary>
    public Guid AccountId { get; init; }
    /// <summary>Email address of the authenticated account.</summary>
    public string Email { get; init; } = string.Empty;
    /// <summary>Full name of the authenticated account.</summary>
    public string FullName { get; init; } = string.Empty;
    /// <summary>Role used for this authenticated session.</summary>
    public string Role { get; init; } = string.Empty;
    /// <summary>Department role assigned to an organization staff account.</summary>
    public string? DepartmentRole { get; init; }
    /// <summary>Whether the staff account may manage company recruitment.</summary>
    public bool CanManageRecruitment { get; init; }
    /// <summary>Organization associated with the authenticated role, when applicable.</summary>
    public Guid? OrganizationId { get; init; }
    /// <summary>Bearer token used to authenticate API requests.</summary>
    public string AccessToken { get; init; } = string.Empty;
    /// <summary>UTC expiration time of the access token.</summary>
    public DateTimeOffset AccessTokenExpiresAtUtc { get; init; }
    /// <summary>Token used to request renewed authentication credentials.</summary>
    public string RefreshToken { get; init; } = string.Empty;
    /// <summary>UTC expiration time of the refresh token.</summary>
    public DateTimeOffset RefreshTokenExpiresAtUtc { get; init; }
}

/// <summary>Login outcome, including required role selection or completed authentication.</summary>
public sealed class LoginStepDto
{
    /// <summary>Identifier of the user completing authentication.</summary>
    public Guid UserId { get; init; }
    /// <summary>Whether the user must select an available role to continue.</summary>
    public bool RequiresRoleSelection { get; init; }
    /// <summary>Roles the user may select for this login.</summary>
    public IReadOnlyCollection<string> AvailableRoles { get; init; } = Array.Empty<string>();
    /// <summary>Token required to complete role selection, when needed.</summary>
    public string? SelectionToken { get; init; }
    /// <summary>Authentication credentials when login is complete.</summary>
    public LoginResultDto? Authentication { get; init; }
}

/// <summary>Account identifier, email, and verification state returned after registration.</summary>
public sealed class RegisteredAccountDto
{
    /// <summary>Identifier of the newly registered account.</summary>
    public Guid AccountId { get; init; }
    /// <summary>Email address registered for the account.</summary>
    public string Email { get; init; } = string.Empty;
    /// <summary>Whether the account email address is verified.</summary>
    public bool IsVerified { get; init; }
}

/// <summary>The current account identity, contact details, visibility, education, and address.</summary>
public sealed class CurrentAccountDto
{
    /// <summary>Identifier of the current account.</summary>
    public Guid AccountId { get; init; }
    /// <summary>Email address of the current account.</summary>
    public string Email { get; init; } = string.Empty;
    /// <summary>First name on the account profile.</summary>
    public string FirstName { get; init; } = string.Empty;
    /// <summary>Last name on the account profile.</summary>
    public string LastName { get; init; } = string.Empty;
    /// <summary>Full name assembled from the profile name.</summary>
    public string FullName { get; init; } = string.Empty;
    /// <summary>Role represented by the current account.</summary>
    public string Role { get; init; } = string.Empty;
    /// <summary>Whether the account has completed email verification.</summary>
    public bool IsVerified { get; init; }
    /// <summary>Profile nickname.</summary>
    public string NickName { get; init; } = string.Empty;
    /// <summary>URL of the profile image.</summary>
    public string ImageUrl { get; init; } = string.Empty;
    /// <summary>Profile biography.</summary>
    public string Bio { get; init; } = string.Empty;
    /// <summary>Contact phone number on the profile.</summary>
    public string PhoneNumber { get; init; } = string.Empty;
    /// <summary>GitHub profile URL.</summary>
    public string GitHubUrl { get; init; } = string.Empty;
    /// <summary>LinkedIn profile URL.</summary>
    public string LinkedInUrl { get; init; } = string.Empty;
    /// <summary>Whether the user profile is visible publicly.</summary>
    public bool IsPublic { get; init; }
    /// <summary>Education entries on the profile.</summary>
    public IReadOnlyCollection<ProfileEducationDto> Education { get; init; } = Array.Empty<ProfileEducationDto>();
    /// <summary>Address details on the profile.</summary>
    public ProfileAddressDto Address { get; init; } = new();
}

/// <summary>An education entry in an account profile.</summary>
public sealed class ProfileEducationDto
{
    /// <summary>School or institution attended.</summary>
    public string Institution { get; init; } = string.Empty;
    /// <summary>Degree earned or pursued.</summary>
    public string Degree { get; init; } = string.Empty;
    /// <summary>Academic field of study.</summary>
    public string FieldOfStudy { get; init; } = string.Empty;
    /// <summary>Education start date, when supplied.</summary>
    public DateOnly? StartDate { get; init; }
    /// <summary>Education end date, when supplied.</summary>
    public DateOnly? EndDate { get; init; }
}

/// <summary>Street, city, and country details for an account profile.</summary>
public sealed class ProfileAddressDto
{
    /// <summary>Street portion of the profile address.</summary>
    public string Street { get; init; } = string.Empty;
    /// <summary>City portion of the profile address.</summary>
    public string City { get; init; } = string.Empty;
    /// <summary>Country portion of the profile address.</summary>
    public string Country { get; init; } = string.Empty;
}

/// <summary>Publicly visible user identity, biography, links, education, and skills.</summary>
public sealed class PublicUserProfileDto
{
    /// <summary>Identifier of the profiled user.</summary>
    public Guid UserId { get; init; }
    /// <summary>Public first name.</summary>
    public string FirstName { get; init; } = string.Empty;
    /// <summary>Public last name.</summary>
    public string LastName { get; init; } = string.Empty;
    /// <summary>Public full name.</summary>
    public string FullName { get; init; } = string.Empty;
    /// <summary>Public profile nickname.</summary>
    public string NickName { get; init; } = string.Empty;
    /// <summary>URL of the public profile image.</summary>
    public string ImageUrl { get; init; } = string.Empty;
    /// <summary>Public profile biography.</summary>
    public string Bio { get; init; } = string.Empty;
    /// <summary>Public GitHub profile URL.</summary>
    public string GitHubUrl { get; init; } = string.Empty;
    /// <summary>Public LinkedIn profile URL.</summary>
    public string LinkedInUrl { get; init; } = string.Empty;
    /// <summary>Education entries exposed on the public profile.</summary>
    public IReadOnlyCollection<ProfileEducationDto> Education { get; init; } = Array.Empty<ProfileEducationDto>();
    /// <summary>Skills exposed on the public profile.</summary>
    public IReadOnlyCollection<PublicUserSkillDto> Skills { get; init; } = Array.Empty<PublicUserSkillDto>();
}

/// <summary>A skill on a public profile, including level and endorsement count.</summary>
public sealed class PublicUserSkillDto
{
    /// <summary>Identifier of the skill shown on the profile.</summary>
    public Guid SkillId { get; init; }
    /// <summary>Display name of the public skill.</summary>
    public string Name { get; init; } = string.Empty;
    /// <summary>Category assigned to the public skill.</summary>
    public string Category { get; init; } = string.Empty;
    /// <summary>Proficiency level shown for the public skill.</summary>
    public string Level { get; init; } = string.Empty;
    /// <summary>Number of endorsements displayed for the skill.</summary>
    public int EndorsementCount { get; init; }
}
