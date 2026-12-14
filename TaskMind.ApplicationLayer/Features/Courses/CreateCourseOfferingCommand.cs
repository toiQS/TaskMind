using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Courses;

/// <summary>Creates a scheduled offering for a course at the specified school.</summary>
public sealed record CreateCourseOfferingCommand(Guid SchoolId, CourseOfferingRequest Request)
    : IRequest<ServiceResult<Guid>>;

public sealed partial class CourseOfferingHandlers : IRequestHandler<CreateCourseOfferingCommand, ServiceResult<Guid>>
{
    /// <summary>Verifies school authority and schedule availability before creating the offering.</summary>
    public async Task<ServiceResult<Guid>> Handle(
        CreateCourseOfferingCommand command,
        CancellationToken ct)
    {
        var school = await _db.Schools.SingleOrDefaultAsync(item => item.Id == command.SchoolId, ct);
        if (school is null) return ServiceResult<Guid>.NotFound("Không tìm thấy cơ sở đào tạo.");
        if (!await CanManageSchool(school.Id, ct))
            return ServiceResult<Guid>.Forbidden();
        if (!TrySchedule(
                command.Request.ScheduleDays,
                command.Request.StartTime,
                command.Request.EndTime,
                out var days,
                out var start,
                out var end))
            return ServiceResult<Guid>.Failure("Ngày hoặc khung giờ học không hợp lệ.");

        var course = await _db.Courses.SingleOrDefaultAsync(
            item => item.Id == command.Request.CourseId && item.SchoolId == school.Id, ct);
        var teacher = await _db.Teachers.SingleOrDefaultAsync(
            item => item.Id == command.Request.TeacherId && item.SchoolId == school.Id, ct);
        if (course is null || teacher is null)
            return ServiceResult<Guid>.Failure("Môn học hoặc giảng viên không thuộc cơ sở đào tạo.");
        var offering = CourseOffering.Create(
            course, teacher, days, start, end, command.Request.Location, command.Request.Capacity);
        if (!offering.IsSuccess || offering.Data is null)
            return ServiceResult<Guid>.Failure(offering.Message);
        if (await HasScheduleConflict(offering.Data, null, ct))
            return ServiceResult<Guid>.Failure("Lịch học bị trùng giảng viên hoặc địa điểm.");

        _db.CourseOfferings.Add(offering.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(offering.Data.Id, "Đã tạo lịch mở lớp.");
    }
}
