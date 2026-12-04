using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record ForceRemoveProjectMemberCommand(Guid ProjectId, Guid MemberId, string? Reason)
    : IRequest<ServiceResult>;
