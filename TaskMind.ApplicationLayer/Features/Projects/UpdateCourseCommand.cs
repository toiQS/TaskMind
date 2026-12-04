using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record UpdateCourseCommand(Guid CourseId, string Name) : IRequest<ServiceResult>;

public sealed partial class CourseManagementHandlers : IRequestHandler<UpdateCourseCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(
        UpdateCourseCommand command, CancellationToken ct)
    {
        var course = await _db.Courses.SingleOrDefaultAsync(item => item.Id == command.CourseId, ct);
        if (course is null)
            return ServiceResult.NotFound("Không tìm thấy khoá học.");
        if (!await CanManageCourseAsync(course.SchoolId, ct))
            return ServiceResult.Forbidden("Bạn không có quyền cập nhật khoá học này.");
        var updated = course.UpdateDetails(command.Name);
        if (!updated.IsSuccess)
            return ServiceResult.Failure(updated.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Cập nhật khoá học thành công.");
    }
}
