using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Courses;

/// <summary>Updates the schedule, location, and capacity of a course offering.</summary>
public sealed record UpdateCourseOfferingCommand(
    Guid SchoolId,
    Guid OfferingId,
    UpdateCourseOfferingRequest Request)
    : IRequest<ServiceResult>;

public sealed partial class CourseOfferingHandlers : IRequestHandler<UpdateCourseOfferingCommand, ServiceResult>
{
    /// <summary>Checks management access and schedule conflicts before saving the changes.</summary>
    public async Task<ServiceResult> Handle(UpdateCourseOfferingCommand command, CancellationToken ct)
    {
        var offering = await _db.CourseOfferings
            .Include(item => item.Enrollments)
            .SingleOrDefaultAsync(
                item => item.Id == command.OfferingId && item.SchoolId == command.SchoolId,
                ct);
        if (offering is null) return ServiceResult.NotFound("Không tìm thấy lớp học.");
        if (!await CanManageSchool(offering.SchoolId, ct)) return ServiceResult.Forbidden();
        if (!TrySchedule(
                command.Request.ScheduleDays,
                command.Request.StartTime,
                command.Request.EndTime,
                out var days,
                out var start,
                out var end))
            return ServiceResult.Failure("Ngày hoặc khung giờ học không hợp lệ.");

        var update = offering.UpdateSchedule(
            days, start, end, command.Request.Location, command.Request.Capacity);
        if (!update.IsSuccess) return ServiceResult.Failure(update.Message);
        if (await HasScheduleConflict(offering, offering.Id, ct))
            return ServiceResult.Failure("Lịch học bị trùng giảng viên hoặc địa điểm.");
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã cập nhật lịch học.");
    }
}
