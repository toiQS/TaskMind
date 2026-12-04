namespace TaskMind.ApplicationLayer.Features.Projects;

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
