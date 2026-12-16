using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to link a course to a project.</summary>
public sealed record LinkCourseCommand(Guid ProjectId, Guid CourseId) : IRequest<ServiceResult>;

/// <summary>Handles course management workflows.</summary>
public sealed partial class CourseManagementHandlers : IRequestHandler<LinkCourseCommand, ServiceResult>
{
    /// <summary>Processes the request to link a course to a project.</summary>
    public async Task<ServiceResult> Handle(LinkCourseCommand command, CancellationToken ct)
    {
        var project = await _db.Projects.Include(item => item.Courses)
            .SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null)
            return ServiceResult.NotFound("Không tìm thấy dự án.");
        var account = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManage(_db, account, project, ct))
            return ServiceResult.Forbidden("Chỉ Owner, Project Manager hoặc quản trị viên sở hữu mới có thể liên kết khoá học.");

        var course = await _db.Courses.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == command.CourseId, ct);
        if (course is null)
            return ServiceResult.NotFound("Không tìm thấy khoá học.");
        var linked = project.LinkCourse(course);
        if (!linked.IsSuccess)
            return ServiceResult.Failure(linked.Message);

        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã liên kết khoá học với dự án.");
    }
}
