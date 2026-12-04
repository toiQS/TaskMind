using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ListProjectMembersQuery(Guid ProjectId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<ProjectMemberPageDto>>;
