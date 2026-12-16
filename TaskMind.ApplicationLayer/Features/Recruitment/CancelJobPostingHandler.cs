using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Handles the workflow to cancel a job posting.</summary>
public sealed class CancelJobPostingHandler : IRequestHandler<CancelJobPostingCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public CancelJobPostingHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to cancel a job posting.</summary>
    public async Task<ServiceResult> Handle(CancelJobPostingCommand command, CancellationToken ct)
    {
        var posting = await _db.JobPostings.SingleOrDefaultAsync(item => item.Id == command.JobPostingId, ct);
        if (posting is null) return ServiceResult.NotFound("Không tìm thấy tin tuyển dụng.");
        Account? actor;
        if (command.IsSystemAdmin)
        {
            actor = await RecruitmentRules.GetSystemAdmin(_db, _session, ct);
            if (actor is null) return ServiceResult.Forbidden();
        }
        else
        {
            if (await RecruitmentRules.GetRecruitingCompany(_db, _session, posting.CompanyId, ct) is null)
                return ServiceResult.Forbidden("Chỉ quản trị viên của công ty sở hữu tin mới có thể huỷ tin.");
            actor = await RecruitmentRules.GetCurrentAccount(_db, _session, ct);
        }
        var cancelled = posting.Cancel();
        if (!cancelled.IsSuccess) return ServiceResult.Failure(cancelled.Message);
        if (actor is null) return ServiceResult.Forbidden();
        var audit = AuditLog.Record(
            actor.Id,
            command.IsSystemAdmin ? "JobPostingCancelledByAdmin" : "JobPostingCancelled",
            "JobPosting",
            posting.Id);
        if (!audit.IsSuccess || audit.Data is null) return ServiceResult.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        var recipientIds = await _db.JobApplications
            .Where(item => item.JobPostingId == posting.Id)
            .Select(item => item.UserId)
            .Distinct()
            .ToListAsync(ct);
        var notice = $"Tin tuyển dụng {posting.Title} đã bị huỷ." +
                     (string.IsNullOrWhiteSpace(command.Reason) ? string.Empty : $" Lý do: {command.Reason.Trim()}");
        foreach (var recipientId in recipientIds)
        {
            var notification = Notification.Create(
                recipientId, "Tin tuyển dụng đã bị huỷ", notice, NotificationType.Warning);
            if (!notification.IsSuccess || notification.Data is null)
                return ServiceResult.Error(notification.Message);
            _db.Notifications.Add(notification.Data);
        }
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã huỷ tin tuyển dụng.");
    }
}
