using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.CompanyGroups;

public sealed class CompanyAppointment : EntityBase
{
    public Guid CompanyId { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public DateTime StartsAtUtc { get; private set; }
    public DateTime EndsAtUtc { get; private set; }
    public string Location { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public Guid? RelatedEntityId { get; private set; }
    public CompanyAppointmentProgress Progress { get; private set; }

    private CompanyAppointment() { }

    public static ServiceResult<CompanyAppointment> Create(
        Guid companyId,
        Guid createdByUserId,
        string title,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        string location,
        string category,
        Guid? relatedEntityId,
        DateTimeOffset now)
    {
        if (companyId == Guid.Empty || createdByUserId == Guid.Empty)
            return ServiceResult<CompanyAppointment>.Failure("Công ty hoặc người tạo lịch không hợp lệ.");
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200 ||
            string.IsNullOrWhiteSpace(location) || location.Trim().Length > 500 ||
            string.IsNullOrWhiteSpace(category) || category.Trim().Length > 50)
            return ServiceResult<CompanyAppointment>.Failure("Tiêu đề, địa điểm hoặc loại lịch không hợp lệ.");
        if (startsAt <= now || endsAt <= startsAt || relatedEntityId == Guid.Empty)
            return ServiceResult<CompanyAppointment>.Failure("Thời gian hoặc hồ sơ liên kết không hợp lệ.");

        return ServiceResult<CompanyAppointment>.Success(new CompanyAppointment
        {
            CompanyId = companyId,
            CreatedByUserId = createdByUserId,
            Title = title.Trim(),
            StartsAtUtc = startsAt.UtcDateTime,
            EndsAtUtc = endsAt.UtcDateTime,
            Location = location.Trim(),
            Category = category.Trim(),
            RelatedEntityId = relatedEntityId,
            Progress = CompanyAppointmentProgress.Scheduled
        });
    }

    public ServiceResult UpdateStatus(string status, DateTimeOffset now)
    {
        if (Progress != CompanyAppointmentProgress.Scheduled)
            return ServiceResult.Conflict("Lịch hẹn đã được xử lý.");
        var normalized = status?.Trim().ToLowerInvariant();
        if (normalized == "completed")
        {
            if (now.UtcDateTime < EndsAtUtc)
                return ServiceResult.Conflict("Chỉ hoàn tất lịch hẹn sau thời gian kết thúc.");
            Progress = CompanyAppointmentProgress.Completed;
        }
        else if (normalized == "cancelled")
        {
            if (now.UtcDateTime >= StartsAtUtc)
                return ServiceResult.Conflict("Không thể hủy lịch đã bắt đầu.");
            Progress = CompanyAppointmentProgress.Cancelled;
        }
        else
        {
            return ServiceResult.Failure("Trạng thái phải là completed hoặc cancelled.");
        }

        MarkUpdated();
        return ServiceResult.Success($"Đã cập nhật lịch hẹn: {Progress}.");
    }
}
