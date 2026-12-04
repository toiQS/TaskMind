using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ProjectRevisionDto(
    Guid Id,
    Guid? ParentRevisionId,
    string ManifestHash,
    string Message,
    Guid AuthorAccountId,
    bool IsRedacted,
    string? RedactionReason,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyCollection<RevisionFileEntryInput> Files,
    IReadOnlyCollection<RevisionReviewDto> Reviews);
