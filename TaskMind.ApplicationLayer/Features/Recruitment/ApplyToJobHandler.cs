using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Handles the workflow to apply to a job posting.</summary>
public sealed class ApplyToJobHandler
    : IRequestHandler<ApplyToJobCommand, ServiceResult<JobApplicationItemDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ApplyToJobHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to apply to a job posting.</summary>
    public async Task<ServiceResult<JobApplicationItemDto>> Handle(
        ApplyToJobCommand command, CancellationToken ct)
    {
        var user = await RecruitmentRules.GetCurrentUser(_db, _session, ct);
        if (user is null)
            return ServiceResult<JobApplicationItemDto>.Forbidden(
                "Chỉ người dùng đã xác minh mới có thể ứng tuyển.");
        var posting = await _db.JobPostings.SingleOrDefaultAsync(item => item.Id == command.JobPostingId, ct);
        if (posting is null || posting.PostingStatus != JobPostingStatus.Open)
            return ServiceResult<JobApplicationItemDto>.NotFound(
                "Tin tuyển dụng không tồn tại hoặc không còn mở.");
        var companyActive = await _db.Companies.AnyAsync(company =>
            company.Id == posting.CompanyId && company.IsVerified && company.Status == EntityStatus.Active, ct);
        if (!companyActive)
            return ServiceResult<JobApplicationItemDto>.NotFound(
                "Không tìm thấy công ty đang tuyển dụng.");
        if (await _db.JobApplications.AnyAsync(item =>
                item.JobPostingId == posting.Id && item.UserId == user.Id, ct))
            return ServiceResult<JobApplicationItemDto>.Failure(
                "Bạn đã ứng tuyển vào tin tuyển dụng này.");
        var application = JobApplication.Apply(
            posting, user.Id, command.ResumeReference, command.CoverLetter);
        if (!application.IsSuccess || application.Data is null)
            return ServiceResult<JobApplicationItemDto>.Failure(application.Message);
        _db.JobApplications.Add(application.Data);
        var administratorIds = await _db.AdminCompanies.AsNoTracking()
            .Where(item => item.CompanyId == posting.CompanyId &&
                           item.IsVerified &&
                           item.Status == EntityStatus.Active)
            .Select(item => item.Id)
            .ToListAsync(ct);
        foreach (var administratorId in administratorIds)
        {
            var notification = Notification.Create(
                administratorId,
                "Hồ sơ ứng tuyển mới",
                $"Đã nhận được hồ sơ mới cho tin tuyển dụng {posting.Title}.",
                NotificationType.System);
            if (!notification.IsSuccess || notification.Data is null)
                return ServiceResult<JobApplicationItemDto>.Error(notification.Message);
            _db.Notifications.Add(notification.Data);
        }
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (RecruitmentRules.IsUniqueViolation(
                   exception, "IX_JobApplications_JobPostingId_UserId"))
        {
            return ServiceResult<JobApplicationItemDto>.Failure(
                "Bạn đã ứng tuyển vào tin tuyển dụng này.");
        }
        return ServiceResult<JobApplicationItemDto>.Success(
            new JobApplicationItemDto(
                application.Data.Id,
                application.Data.JobPostingId,
                user.Id,
                user.Profile.NickName,
                application.Data.ApplicationStatus.ToString(),
                application.Data.AppliedAtUtc),
            "Đã gửi hồ sơ ứng tuyển.");
    }
}
