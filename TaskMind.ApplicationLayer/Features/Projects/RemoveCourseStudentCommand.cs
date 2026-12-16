using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to remove a student from a course.</summary>
public sealed record RemoveCourseStudentCommand(Guid CourseId, Guid StudentId) : IRequest<ServiceResult>;

/// <summary>Handles course management workflows.</summary>
public sealed partial class CourseManagementHandlers : IRequestHandler<RemoveCourseStudentCommand, ServiceResult>
{
    /// <summary>Processes the request to remove a student from a course.</summary>
    public async Task<ServiceResult> Handle(
        RemoveCourseStudentCommand command, CancellationToken ct)
    {
        var course = await _db.Courses.Include(item => item.Students)
            .SingleOrDefaultAsync(item => item.Id == command.CourseId, ct);
        if (course is null)
            return ServiceResult.NotFound("Không tìm thấy khoá học.");
        if (!await CanManageCourseAsync(course.SchoolId, ct))
            return ServiceResult.Forbidden("Bạn không có quyền xóa học viên.");
        var removed = course.RemoveStudent(command.StudentId);
        if (!removed.IsSuccess)
            return ServiceResult.Failure(removed.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Xóa học viên khỏi khoá học thành công.");
    }
}
