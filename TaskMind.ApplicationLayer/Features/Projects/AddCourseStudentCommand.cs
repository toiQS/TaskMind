using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record AddCourseStudentCommand(Guid CourseId, Guid StudentId) : IRequest<ServiceResult>;

public sealed partial class CourseManagementHandlers : IRequestHandler<AddCourseStudentCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(
        AddCourseStudentCommand command, CancellationToken ct)
    {
        var course = await _db.Courses.Include(item => item.Students)
            .SingleOrDefaultAsync(item => item.Id == command.CourseId, ct);
        if (course is null)
            return ServiceResult.NotFound("Không tìm thấy khoá học.");
        if (!await CanManageCourseAsync(course.SchoolId, ct))
            return ServiceResult.Forbidden("Bạn không có quyền thêm học viên.");
        var student = await _db.Students.SingleOrDefaultAsync(
            item => item.Id == command.StudentId && item.IsActive, ct);
        if (student is null)
            return ServiceResult.NotFound("Không tìm thấy học viên đang hoạt động.");
        var added = course.AddStudent(student);
        if (!added.IsSuccess)
            return ServiceResult.Failure(added.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Thêm học viên thành công.");
    }
}
