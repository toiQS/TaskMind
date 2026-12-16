using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Handles the workflow to remove a review.</summary>
public sealed class RemoveReviewHandler : IRequestHandler<RemoveReviewCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public RemoveReviewHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to remove a review.</summary>
    public async Task<ServiceResult> Handle(RemoveReviewCommand command, CancellationToken ct)
    {
        var admin = await RecruitmentRules.GetSystemAdmin(_db, _session, ct);
        if (admin is null) return ServiceResult.Forbidden();
        var review = await _db.Reviews.SingleOrDefaultAsync(item => item.Id == command.ReviewId, ct);
        if (review is null || review.Status == EntityStatus.Deleted)
            return ServiceResult.NotFound("Không tìm thấy đánh giá đang hiển thị.");
        review.UpdateStatus(EntityStatus.Deleted);
        var audit = AuditLog.Record(admin.Id, "ReviewRemoved", "Review", review.Id);
        if (!audit.IsSuccess || audit.Data is null) return ServiceResult.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        var notification = Notification.Create(
            review.ReviewerAccountId,
            "Đánh giá đã được gỡ",
            "Đánh giá của bạn đã được gỡ khỏi nội dung công khai." +
            (string.IsNullOrWhiteSpace(command.Reason) ? string.Empty : $" Lý do: {command.Reason.Trim()}"),
            NotificationType.Warning);
        if (!notification.IsSuccess || notification.Data is null)
            return ServiceResult.Error(notification.Message);
        _db.Notifications.Add(notification.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã gỡ đánh giá khỏi nội dung công khai.");
    }
}
