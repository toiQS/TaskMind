using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record InviteSuccessfulApplicantCommand(Guid ApplicationId)
    : IRequest<ServiceResult<Guid>>;
