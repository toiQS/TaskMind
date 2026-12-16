using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to assign a teacher to a course.</summary>
public sealed record AssignCourseTeacherCommand(Guid CourseId, Guid TeacherId) : IRequest<ServiceResult>;

/// <summary>Handles course management workflows.</summary>
public sealed partial class CourseManagementHandlers : IRequestHandler<AssignCourseTeacherCommand, ServiceResult>
{
    /// <summary>Processes the request to assign a teacher to a course.</summary>
    public async Task<ServiceResult> Handle(
        AssignCourseTeacherCommand command, CancellationToken ct)
    {
        var course = await _db.Courses.SingleOrDefaultAsync(item => item.Id == command.CourseId, ct);
        if (course is null)
            return ServiceResult.NotFound("Không tìm thấy khoá học.");
        if (!await CanManageCourseAsync(course.SchoolId, ct))
            return ServiceResult.Forbidden("Bạn không có quyền phân công giảng viên.");
        var teacher = await _db.Teachers.SingleOrDefaultAsync(
            item => item.Id == command.TeacherId && item.IsActive, ct);
        if (teacher is null)
            return ServiceResult.NotFound("Không tìm thấy giảng viên đang hoạt động.");
        var assigned = course.AssignTeacher(teacher);
        if (!assigned.IsSuccess)
            return ServiceResult.Failure(assigned.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Phân công giảng viên thành công.");
    }
}
