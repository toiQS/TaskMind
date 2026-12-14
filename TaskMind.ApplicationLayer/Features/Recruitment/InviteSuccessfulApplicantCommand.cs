using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Request to invite the successful applicant.</summary>
public sealed record InviteSuccessfulApplicantCommand(Guid ApplicationId)
    : IRequest<ServiceResult<Guid>>;
