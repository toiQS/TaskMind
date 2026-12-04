using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectWorkspaceSnapshotDto(
    ProjectWorkspaceDto Workspace,
    Guid? CurrentRevisionId,
    string? ManifestHash,
    bool IsRedacted,
    IReadOnlyCollection<RevisionFileEntryInput> Files);
