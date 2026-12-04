namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectMemberDto(
    Guid Id,
    Guid AccountId,
    string DisplayName,
    string Role,
    bool IsActive,
    DateTime JoinedAt,
    DateTime? LeftAt);
