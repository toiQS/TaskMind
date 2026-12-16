using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Handles the workflow to list a company's job postings.</summary>
public sealed class ListCompanyJobPostingsHandler
    : IRequestHandler<ListCompanyJobPostingsQuery, ServiceResult<JobPostingPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ListCompanyJobPostingsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to list a company's job postings.</summary>
    public async Task<ServiceResult<JobPostingPageDto>> Handle(ListCompanyJobPostingsQuery query, CancellationToken ct)
    {
        if (!RecruitmentRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<JobPostingPageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        if (!RecruitmentRules.TryPostingStatus(query.Status, out var status))
            return ServiceResult<JobPostingPageDto>.Failure("Trạng thái tin tuyển dụng không hợp lệ.");

        var canManageRecruitment =
            await RecruitmentRules.GetRecruitingCompany(_db, _session, query.CompanyId, ct) is not null;
        var companyName = await _db.Companies.AsNoTracking()
            .Where(company =>
                company.Id == query.CompanyId &&
                company.IsVerified &&
                company.Status == EntityStatus.Active)
            .Select(company => company.CompanyName)
            .SingleOrDefaultAsync(ct);
        if (companyName is null)
            return ServiceResult<JobPostingPageDto>.NotFound("Không tìm thấy công ty đang hoạt động.");
        if (!canManageRecruitment && status.HasValue && status.Value != JobPostingStatus.Open)
            return ServiceResult<JobPostingPageDto>.Forbidden("Chỉ quản trị viên tuyển dụng mới có thể xem tin không công khai.");

        var postings = _db.JobPostings.AsNoTracking()
            .Include(item => item.RequiredSkills)
            .Where(item => item.CompanyId == query.CompanyId);
        if (canManageRecruitment)
        {
            if (status.HasValue) postings = postings.Where(item => item.PostingStatus == status.Value);
        }
        else
        {
            postings = postings.Where(item => item.PostingStatus == JobPostingStatus.Open);
        }

        var total = await postings.CountAsync(ct);
        var rows = await postings.OrderByDescending(item => item.CreateAt).ThenBy(item => item.Id)
            .Skip(skip).Take(query.PageSize)
            .ToListAsync(ct);
        var items = rows.Select(item => new JobPostingDto(
            item.Id,
            item.CompanyId,
            companyName,
            item.Title,
            item.RequiredSkillIds.ToArray(),
            item.PostingStatus.ToString(),
            item.CreateAt,
            item.Description,
            item.Location,
            item.EmploymentType,
            item.Position,
            item.WorkingTime,
            item.SalaryMin,
            item.SalaryMax,
            item.Benefits,
            item.Requirements)).ToArray();
        return ServiceResult<JobPostingPageDto>.Success(new JobPostingPageDto(items, query.Page, query.PageSize, total));
    }
}
