using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ListProjectsQuery(
    string? Source,
    string? Status,
    string? Keyword,
    int Page,
    int PageSize) : IRequest<ServiceResult<ProjectPageDto>>;
