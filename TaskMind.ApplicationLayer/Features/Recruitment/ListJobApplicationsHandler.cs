using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Handles the workflow to list applications for a job posting.</summary>
public sealed class ListJobApplicationsHandler
    : IRequestHandler<ListJobApplicationsQuery, ServiceResult<JobApplicationPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ListJobApplicationsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to list applications for a job posting.</summary>
    public async Task<ServiceResult<JobApplicationPageDto>> Handle(ListJobApplicationsQuery query, CancellationToken ct)
    {
        if (!RecruitmentRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<JobApplicationPageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        if (!RecruitmentRules.TryApplicationStatus(query.Status, out var status))
            return ServiceResult<JobApplicationPageDto>.Failure("Trạng thái hồ sơ ứng tuyển không hợp lệ.");
        var posting = await _db.JobPostings.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == query.JobPostingId, ct);
        if (posting is null) return ServiceResult<JobApplicationPageDto>.NotFound("Không tìm thấy tin tuyển dụng.");
        if (await RecruitmentRules.GetRecruitingCompany(_db, _session, posting.CompanyId, ct) is null)
            return ServiceResult<JobApplicationPageDto>.Forbidden("Chỉ nhân sự được cấp quyền tuyển dụng mới có thể xem hồ sơ.");

        var applications = _db.JobApplications.AsNoTracking()
            .Where(item => item.JobPostingId == posting.Id);
        if (status.HasValue) applications = applications.Where(item => item.ApplicationStatus == status.Value);
        var total = await applications.CountAsync(ct);
        var items = await (
                from application in applications
                join user in _db.Users.AsNoTracking() on application.UserId equals user.Id
                orderby application.AppliedAtUtc descending, application.Id
                select new JobApplicationItemDto(
                    application.Id,
                    application.JobPostingId,
                    application.UserId,
                    user.Profile.NickName,
                    application.ApplicationStatus.ToString(),
                    application.AppliedAtUtc))
            .Skip(skip).Take(query.PageSize).ToListAsync(ct);
        return ServiceResult<JobApplicationPageDto>.Success(
            new JobApplicationPageDto(items, query.Page, query.PageSize, total));
    }
}
