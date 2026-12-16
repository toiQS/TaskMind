using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Handles the workflow to change a job application's workflow status.</summary>
public sealed class TransitionJobApplicationHandler
    : IRequestHandler<TransitionJobApplicationCommand, ServiceResult<JobApplicationItemDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public TransitionJobApplicationHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to change a job application's workflow status.</summary>
    public async Task<ServiceResult<JobApplicationItemDto>> Handle(
        TransitionJobApplicationCommand command, CancellationToken ct)
    {
        if (!Enum.TryParse<ApplicationStatus>(command.Status, true, out var status) ||
            !Enum.IsDefined(status) ||
            !string.Equals(Enum.GetName(status), command.Status.Trim(), StringComparison.OrdinalIgnoreCase))
            return ServiceResult<JobApplicationItemDto>.Failure("Trạng thái hồ sơ ứng tuyển không hợp lệ.");
        var application = await _db.JobApplications.SingleOrDefaultAsync(item => item.Id == command.ApplicationId, ct);
        if (application is null) return ServiceResult<JobApplicationItemDto>.NotFound("Không tìm thấy hồ sơ ứng tuyển.");
        var posting = await _db.JobPostings.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == application.JobPostingId, ct);
        if (posting is null) return ServiceResult<JobApplicationItemDto>.NotFound("Không tìm thấy tin tuyển dụng.");
        if (await RecruitmentRules.GetRecruitingCompany(_db, _session, posting.CompanyId, ct) is null)
            return ServiceResult<JobApplicationItemDto>.Forbidden("Chỉ nhân sự được cấp quyền tuyển dụng mới có thể xử lý hồ sơ.");
        var changed = application.UpdateStatus(status);
        if (!changed.IsSuccess) return ServiceResult<JobApplicationItemDto>.Failure(changed.Message);
        var notification = Notification.Create(
            application.UserId,
            "Cập nhật hồ sơ ứng tuyển",
            $"Trạng thái hồ sơ ứng tuyển của bạn đã thay đổi thành {status}.",
            status is ApplicationStatus.Accepted or ApplicationStatus.Shortlisted
                ? NotificationType.Success
                : status == ApplicationStatus.Rejected ? NotificationType.Warning : NotificationType.System);
        if (!notification.IsSuccess || notification.Data is null)
            return ServiceResult<JobApplicationItemDto>.Error(notification.Message);
        _db.Notifications.Add(notification.Data);
        await _db.SaveChangesAsync(ct);
        var applicantName = await _db.Users.AsNoTracking()
            .Where(user => user.Id == application.UserId)
            .Select(user => user.Profile.NickName)
            .SingleOrDefaultAsync(ct) ?? string.Empty;
        return ServiceResult<JobApplicationItemDto>.Success(
            new JobApplicationItemDto(
                application.Id,
                application.JobPostingId,
                application.UserId,
                applicantName,
                application.ApplicationStatus.ToString(),
                application.AppliedAtUtc),
            "Đã cập nhật trạng thái hồ sơ ứng tuyển.");
    }
}
