using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Handles the workflow to publish a job posting.</summary>
public sealed class PublishJobPostingHandler : IRequestHandler<PublishJobPostingCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public PublishJobPostingHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to publish a job posting.</summary>
    public async Task<ServiceResult> Handle(PublishJobPostingCommand command, CancellationToken ct)
    {
        var posting = await _db.JobPostings.SingleOrDefaultAsync(item => item.Id == command.JobPostingId, ct);
        if (posting is null) return ServiceResult.NotFound("Không tìm thấy tin tuyển dụng.");
        if (await RecruitmentRules.GetRecruitingCompany(_db, _session, posting.CompanyId, ct) is null)
            return ServiceResult.Forbidden("Chỉ quản trị viên của công ty sở hữu tin mới có thể đăng tin.");
        var companyActive = await _db.Companies.AnyAsync(company =>
            company.Id == posting.CompanyId && company.IsVerified && company.Status == EntityStatus.Active, ct);
        if (!companyActive) return ServiceResult.Failure("Công ty phải đang hoạt động để đăng tin.");
        var opened = posting.Open();
        if (!opened.IsSuccess) return ServiceResult.Failure(opened.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã đăng tin tuyển dụng.");
    }
}
