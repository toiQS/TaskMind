namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectRequest(
    string Title,
    string Description,
    string SourceType,
    Guid? OwningEntityId,
    bool IsExchangeProject = false);
