using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles project member role changes.</summary>
public sealed class ChangeProjectMemberRoleHandler
    : IRequestHandler<ChangeProjectMemberRoleCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ChangeProjectMemberRoleHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to change a project member role.</summary>
    public async Task<ServiceResult> Handle(ChangeProjectMemberRoleCommand command, CancellationToken ct)
    {
        if (!ProjectRules.TryEnum(command.Role, out ProjectRole? role) || !role.HasValue ||
            role.Value == ProjectRole.Owner)
            return ServiceResult.Failure("Vai trò thành viên dự án không hợp lệ.");
        var project = await _db.Projects.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null) return ServiceResult.NotFound("Không tìm thấy dự án.");
        var member = project.Members.SingleOrDefault(item =>
            item.Id == command.MemberId && item.IsActive);
        if (member is null) return ServiceResult.NotFound("Không tìm thấy thành viên đang hoạt động.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.IsProjectOwner(_db, actor, project.Id, ct))
            return ServiceResult.Forbidden("Chỉ Owner của dự án mới có thể đổi vai trò.");
        var changed = project.ChangeMemberRole(member.AccountId, role.Value);
        if (!changed.IsSuccess) return ServiceResult.Failure(changed.Message);
        var audit = AuditLog.Record(actor!.Id, "ProjectMemberRoleChanged", "ProjectMember", member.Id);
        if (!audit.IsSuccess || audit.Data is null) return ServiceResult.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        var notification = Notification.Create(
            member.AccountId,
            "Vai trò dự án đã thay đổi",
            $"Vai trò của bạn trong dự án {project.Title} đã được đổi thành {role.Value}.",
            NotificationType.System);
        if (!notification.IsSuccess || notification.Data is null)
            return ServiceResult.Error(notification.Message);
        _db.Notifications.Add(notification.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã đổi vai trò thành viên dự án.");
    }
}
