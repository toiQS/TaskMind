using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record GetJobPostingQuery(Guid JobPostingId)
    : IRequest<ServiceResult<JobPostingDto>>;
