using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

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
