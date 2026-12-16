using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a query to list project members.</summary>
public sealed record ListProjectMembersQuery(Guid ProjectId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<ProjectMemberPageDto>>;
