using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Criteria for browsing publicly available job postings.</summary>
public sealed record ListOpenJobPostingsQuery(int Page = 1, int PageSize = 20)
    : IRequest<ServiceResult<JobPostingPageDto>>;

/// <summary>Lists open postings from verified, active companies.</summary>
public sealed class ListOpenJobPostingsHandler
    : IRequestHandler<ListOpenJobPostingsQuery, ServiceResult<JobPostingPageDto>>
{
    private readonly IApplicationDbContext _db;

    public ListOpenJobPostingsHandler(IApplicationDbContext db) => _db = db;

    public async Task<ServiceResult<JobPostingPageDto>> Handle(
        ListOpenJobPostingsQuery query,
        CancellationToken cancellationToken)
    {
        if (!RecruitmentRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<JobPostingPageDto>.Failure("Page hoặc PageSize không hợp lệ.");

        var postings = from posting in _db.JobPostings.AsNoTracking()
                           .Include(item => item.RequiredSkills)
                       join company in _db.Companies.AsNoTracking()
                           on posting.CompanyId equals company.Id
                       where posting.PostingStatus == JobPostingStatus.Open &&
                             company.IsVerified &&
                             company.Status == EntityStatus.Active
                       select new { Posting = posting, CompanyName = company.CompanyName };

        var totalCount = await postings.CountAsync(cancellationToken);
        var rows = await postings
            .OrderByDescending(item => item.Posting.CreateAt)
            .ThenBy(item => item.Posting.Id)
            .Skip(skip)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        var items = rows.Select(item => new JobPostingDto(
            item.Posting.Id,
            item.Posting.CompanyId,
            item.CompanyName,
            item.Posting.Title,
            item.Posting.RequiredSkillIds.ToArray(),
            item.Posting.PostingStatus.ToString(),
            item.Posting.CreateAt)).ToArray();

        return ServiceResult<JobPostingPageDto>.Success(
            new JobPostingPageDto(items, query.Page, query.PageSize, totalCount));
    }
}
