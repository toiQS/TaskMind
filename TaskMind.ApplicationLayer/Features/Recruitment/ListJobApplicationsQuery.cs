using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Criteria for retrieving applications for a job posting.</summary>
public sealed record ListJobApplicationsQuery(Guid JobPostingId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<JobApplicationPageDto>>;
