using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record PushProjectRevisionRequest(
    Guid WorkspaceId,
    Guid? BaseRevisionId,
    string Message,
    IReadOnlyCollection<RevisionFileEntryInput> Files);
