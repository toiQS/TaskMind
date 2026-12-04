using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record UpdateJobPostingCommand(Guid JobPostingId, JobPostingRequest Request)
    : IRequest<ServiceResult>;
