using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to unlink a course from a project.</summary>
public sealed record UnlinkCourseCommand(Guid ProjectId, Guid CourseId) : IRequest<ServiceResult>;

/// <summary>Handles course management workflows.</summary>
public sealed partial class CourseManagementHandlers : IRequestHandler<UnlinkCourseCommand, ServiceResult>
{
    /// <summary>Processes the request to unlink a course from a project.</summary>
    public async Task<ServiceResult> Handle(UnlinkCourseCommand command, CancellationToken ct)
    {
        var project = await _db.Projects.Include(item => item.Courses)
            .SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null)
            return ServiceResult.NotFound("Không tìm thấy dự án.");
        var account = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManage(_db, account, project, ct))
            return ServiceResult.Forbidden("Chỉ Owner, Project Manager hoặc quản trị viên sở hữu mới có thể huỷ liên kết khoá học.");

        var unlinked = project.UnlinkCourse(command.CourseId);
        if (!unlinked.IsSuccess)
            return ServiceResult.Failure(unlinked.Message);

        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã huỷ liên kết khoá học khỏi dự án.");
    }
}
