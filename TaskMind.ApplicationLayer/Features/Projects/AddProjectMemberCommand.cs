using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record AddProjectMemberCommand(Guid ProjectId, Guid AccountId, string Role)
    : IRequest<ServiceResult>;
