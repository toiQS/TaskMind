using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a query to list projects.</summary>
public sealed record ListProjectsQuery(
    string? Source,
    string? Status,
    string? Keyword,
    int Page,
    int PageSize,
    bool OnlyOwnedByCurrentUser = false) : IRequest<ServiceResult<ProjectPageDto>>;
