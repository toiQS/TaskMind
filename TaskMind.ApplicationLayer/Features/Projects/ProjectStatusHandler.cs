using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles project status workflows.</summary>
public sealed class ProjectStatusHandler : IRequestHandler<ProjectStatusCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ProjectStatusHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to change a project status.</summary>
    public async Task<ServiceResult> Handle(ProjectStatusCommand command, CancellationToken ct)
    {
        var project = await _db.Projects.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null) return ServiceResult.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (command.Force)
        {
            if (actor is not Admin { IsVerified: true, Status: EntityStatus.Active })
                return ServiceResult.Forbidden();
        }
        else if (!await ProjectRules.CanManage(_db, actor, project, ct))
        {
            return ServiceResult.Forbidden("Chỉ Owner, Project Manager hoặc quản trị viên sở hữu mới có thể đổi trạng thái.");
        }

        var transition = command.Status switch
        {
            ProjectStatus.Paused when command.Force => project.Pause(),
            ProjectStatus.Paused => project.Pause(),
            ProjectStatus.InProgress => project.Resume(),
            ProjectStatus.Completed => project.Complete(),
            ProjectStatus.Cancelled => project.Cancel(),
            _ => TaskMind.DomainLayer.TaskMind.Domain.Commons.Result.Result.Failure("Trạng thái dự án không hợp lệ.")
        };
        if (!transition.IsSuccess) return ServiceResult.Failure(transition.Message);

        if (command.Force)
        {
            var audit = AuditLog.Record(
                actor!.Id,
                command.Status == ProjectStatus.Paused ? "ProjectForcePaused" : "ProjectForceCancelled",
                "Project",
                project.Id);
            if (!audit.IsSuccess || audit.Data is null) return ServiceResult.Error(audit.Message);
            _db.AuditLogs.Add(audit.Data);
        }

        if (command.Status is ProjectStatus.Completed or ProjectStatus.Cancelled)
            await ProjectResourceRules.RevokeProjectWorkspacesAsync(_db, project.Id, ct);

        var notice = ProjectRules.StatusMessage(project, command.Status, command.Reason);
        foreach (var accountId in project.Members.Where(member => member.IsActive).Select(member => member.AccountId))
        {
            var notification = Notification.Create(
                accountId,
                $"Cập nhật dự án: {project.Title}",
                notice,
                command.Status is ProjectStatus.Cancelled or ProjectStatus.Paused
                    ? NotificationType.Warning
                    : NotificationType.System);
            if (!notification.IsSuccess || notification.Data is null)
                return ServiceResult.Error(notification.Message);
            _db.Notifications.Add(notification.Data);
        }

        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success($"Đã cập nhật trạng thái dự án thành {command.Status}.");
    }
}
