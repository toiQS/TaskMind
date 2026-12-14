namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries project member data returned by application operations.</summary>
public sealed record ProjectMemberDto(
    Guid Id,
    Guid AccountId,
    string DisplayName,
    string Role,
    bool IsActive,
    DateTime JoinedAt,
    DateTime? LeftAt);
