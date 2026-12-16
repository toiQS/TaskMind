using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Criteria for retrieving a company's job postings.</summary>
public sealed record ListCompanyJobPostingsQuery(Guid CompanyId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<JobPostingPageDto>>;
