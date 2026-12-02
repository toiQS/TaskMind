using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectWorkspaceSnapshotDto(
    ProjectWorkspaceDto Workspace,
    Guid? CurrentRevisionId,
    string? ManifestHash,
    bool IsRedacted,
    IReadOnlyCollection<RevisionFileEntryInput> Files);
