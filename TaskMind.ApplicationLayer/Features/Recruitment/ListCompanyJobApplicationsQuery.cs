using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

public sealed record ListCompanyJobApplicationsQuery(
    Guid CompanyId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<CompanyJobApplicationPageDto>>;

public sealed record CompanyJobApplicationPageDto(
    IReadOnlyCollection<CompanyJobApplicationItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record CompanyJobApplicationItemDto(
    Guid Id,
    Guid JobPostingId,
    Guid UserId,
    string CandidateName,
    string JobTitle,
    string Status,
    DateTime AppliedAtUtc);

public sealed class ListCompanyJobApplicationsHandler
    : IRequestHandler<ListCompanyJobApplicationsQuery, ServiceResult<CompanyJobApplicationPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ListCompanyJobApplicationsHandler(
        IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<CompanyJobApplicationPageDto>> Handle(
        ListCompanyJobApplicationsQuery query, CancellationToken ct)
    {
        if (!RecruitmentRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<CompanyJobApplicationPageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        if (!RecruitmentRules.TryApplicationStatus(query.Status, out var status))
            return ServiceResult<CompanyJobApplicationPageDto>.Failure("Trạng thái hồ sơ ứng tuyển không hợp lệ.");
        if (await RecruitmentRules.GetRecruitingCompany(_db, _session, query.CompanyId, ct) is null)
            return ServiceResult<CompanyJobApplicationPageDto>.Forbidden(
                "Chỉ nhân sự được cấp quyền tuyển dụng mới có thể xem hồ sơ.");

        var applications =
            from application in _db.JobApplications.AsNoTracking()
            join posting in _db.JobPostings.AsNoTracking()
                on application.JobPostingId equals posting.Id
            join user in _db.Users.AsNoTracking() on application.UserId equals user.Id
            where posting.CompanyId == query.CompanyId
            select new { application, posting, user };
        if (status.HasValue)
            applications = applications.Where(item => item.application.ApplicationStatus == status.Value);

        var total = await applications.CountAsync(ct);
        var items = await applications
            .OrderByDescending(item => item.application.AppliedAtUtc)
            .ThenBy(item => item.application.Id)
            .Skip(skip)
            .Take(query.PageSize)
            .Select(item => new CompanyJobApplicationItemDto(
                item.application.Id,
                item.application.JobPostingId,
                item.application.UserId,
                item.user.Profile.NickName,
                item.posting.Title,
                item.application.ApplicationStatus.ToString(),
                item.application.AppliedAtUtc))
            .ToArrayAsync(ct);

        return ServiceResult<CompanyJobApplicationPageDto>.Success(
            new CompanyJobApplicationPageDto(items, query.Page, query.PageSize, total));
    }
}
