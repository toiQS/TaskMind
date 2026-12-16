namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries the fields used to create or update a project.</summary>
public sealed record ProjectRequest(
    string Title,
    string Description,
    string SourceType,
    Guid? OwningEntityId,
    bool IsExchangeProject = false);
