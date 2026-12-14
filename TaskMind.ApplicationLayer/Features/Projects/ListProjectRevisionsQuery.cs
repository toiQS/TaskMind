using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a query to list project revisions.</summary>
public sealed record ListProjectRevisionsQuery(Guid ProjectId, int Page, int PageSize)
    : IRequest<ServiceResult<ProjectRevisionPageDto>>;
