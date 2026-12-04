using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ChangeProjectMemberRoleCommand(Guid ProjectId, Guid MemberId, string Role)
    : IRequest<ServiceResult>;
