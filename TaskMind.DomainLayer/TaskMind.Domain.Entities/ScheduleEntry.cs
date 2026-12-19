using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

[Index(nameof(OwnerAccountId), nameof(StartsAtUtc), nameof(EndsAtUtc))]
public sealed class ScheduleEntry : AggregateRoot
{
    public Guid OwnerAccountId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(OwnerAccountId))]
    public Account OwnerAccount { get; private set; } = null!;
    public Guid? SchoolId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(SchoolId))]
    public School? School { get; private set; }
    public Guid? CompanyId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(CompanyId))]
    public Company? Company { get; private set; }
    public Guid? RelatedEntityId { get; private set; }
    public DateTimeOffset StartsAtUtc { get; private set; }
    public DateTimeOffset EndsAtUtc { get; private set; }
    public string Location { get; private set; } = string.Empty;
    public ScheduleEntryCategory Category { get; private set; }
    public ScheduleEntryStatus WorkflowStatus { get; private set; } = ScheduleEntryStatus.Scheduled;

    private ScheduleEntry() { }

    public static Result<ScheduleEntry> Create(
        Guid ownerAccountId,
        string title,
        DateTimeOffset startsAtUtc,
        DateTimeOffset endsAtUtc,
        string location,
        ScheduleEntryCategory category,
        Guid? schoolId = null,
        Guid? companyId = null,
        Guid? relatedEntityId = null)
    {
        if (ownerAccountId == Guid.Empty)
            return Result<ScheduleEntry>.Failure("OwnerAccountId không hợp lệ.");
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200)
            return Result<ScheduleEntry>.Failure("Tên sự kiện không hợp lệ.");
        if (endsAtUtc <= startsAtUtc)
            return Result<ScheduleEntry>.Failure("Thời gian kết thúc phải sau thời gian bắt đầu.");
        if (!Enum.IsDefined(category))
            return Result<ScheduleEntry>.Failure("Loại lịch không hợp lệ.");

        var entry = new ScheduleEntry
        {
            OwnerAccountId = ownerAccountId,
            SchoolId = schoolId,
            CompanyId = companyId,
            RelatedEntityId = relatedEntityId,
            StartsAtUtc = startsAtUtc,
            EndsAtUtc = endsAtUtc,
            Location = location?.Trim() ?? string.Empty,
            Category = category
        };
        entry.SetName(title.Trim());
        return Result<ScheduleEntry>.Success(entry);
    }

    public Result Update(string title, DateTimeOffset startsAtUtc, DateTimeOffset endsAtUtc, string location)
    {
        if (WorkflowStatus != ScheduleEntryStatus.Scheduled)
            return Result.Failure("Không thể cập nhật lịch hẹn đã hoàn tất hoặc đã hủy.");
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200)
            return Result.Failure("Tên sự kiện không hợp lệ.");
        if (endsAtUtc <= startsAtUtc)
            return Result.Failure("Thời gian kết thúc phải sau thời gian bắt đầu.");
        SetName(title.Trim());
        StartsAtUtc = startsAtUtc;
        EndsAtUtc = endsAtUtc;
        Location = location?.Trim() ?? string.Empty;
        return Result.Success();
    }

    public Result SetStatus(ScheduleEntryStatus status)
    {
        if (status is not (ScheduleEntryStatus.Completed or ScheduleEntryStatus.Cancelled))
            return Result.Failure("Trạng thái lịch hẹn không hợp lệ.");
        if (WorkflowStatus != ScheduleEntryStatus.Scheduled)
            return Result.Failure("Chỉ lịch hẹn đang diễn ra mới có thể được hoàn tất hoặc hủy.");

        WorkflowStatus = status;
        return Result.Success();
    }
}
