using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record ListJobApplicationsQuery(Guid JobPostingId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<JobApplicationPageDto>>;
