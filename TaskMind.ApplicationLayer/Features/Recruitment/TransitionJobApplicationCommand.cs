using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Request to change a job application's workflow status.</summary>
public sealed record TransitionJobApplicationCommand(Guid ApplicationId, string Status)
    : IRequest<ServiceResult<JobApplicationItemDto>>;
