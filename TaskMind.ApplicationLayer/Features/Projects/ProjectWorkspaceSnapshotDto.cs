using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries project workspace snapshot data returned by application operations.</summary>
public sealed record ProjectWorkspaceSnapshotDto(
    ProjectWorkspaceDto Workspace,
    Guid? CurrentRevisionId,
    string? ManifestHash,
    bool IsRedacted,
    IReadOnlyCollection<RevisionFileEntryInput> Files);
