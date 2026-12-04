using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record ListCompanyJobPostingsQuery(Guid CompanyId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<JobPostingPageDto>>;
