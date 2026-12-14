using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Criteria for retrieving a job posting.</summary>
public sealed record GetJobPostingQuery(Guid JobPostingId)
    : IRequest<ServiceResult<JobPostingDto>>;
