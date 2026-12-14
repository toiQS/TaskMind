using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries project revision data returned by application operations.</summary>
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
