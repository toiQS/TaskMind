using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

internal static class ProjectResourceMappings
{
    public static ProjectRevisionDto ToDto(ProjectRevision item) => new(
        item.Id,
        item.ParentRevisionId,
        item.ManifestHash,
        item.Message,
        item.AuthorAccountId,
        item.IsRedacted,
        item.RedactionReason,
        item.CreatedAtUtc,
        item.IsRedacted
            ? Array.Empty<RevisionFileEntryInput>()
            : item.Files.Select(ToInput).ToArray(),
        item.Reviews.Select(review => new RevisionReviewDto(
            review.ReviewerAccountId,
            review.ReviewerRole.ToString(),
            review.Result.ToString(),
            review.Comment,
            review.ReviewedAtUtc)).ToArray());

    public static ProjectWorkspaceDto ToDto(LocalProjectWorkspace item) => new(
        item.Id,
        item.DeviceName,
        item.Environment.ToString(),
        item.BaseRevisionId,
        item.WorkspaceStatus.ToString(),
        item.LastSyncedAtUtc);

    public static RevisionFileEntryInput ToInput(RevisionFileEntry item) =>
        new(item.Path, item.StorageObjectRef, item.ContentHash, item.Size);
}
