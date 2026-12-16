using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries the fields required to push project revision.</summary>
public sealed record PushProjectRevisionRequest(
    Guid WorkspaceId,
    Guid? BaseRevisionId,
    string Message,
    IReadOnlyCollection<RevisionFileEntryInput> Files);
