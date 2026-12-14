namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries project data returned by application operations.</summary>
public sealed record ProjectDto(
    Guid Id,
    string Title,
    string Description,
    string SourceType,
    Guid? OwningEntityId,
    bool IsExchangeProject,
    string Status,
    int ActiveMemberCount,
    DateTime CreatedAtUtc);
