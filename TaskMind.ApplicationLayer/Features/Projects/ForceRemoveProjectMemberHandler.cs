using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles forced removal of project members.</summary>
public sealed class ForceRemoveProjectMemberHandler
    : IRequestHandler<ForceRemoveProjectMemberCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ForceRemoveProjectMemberHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to force remove project member.</summary>
    public async Task<ServiceResult> Handle(ForceRemoveProjectMemberCommand command, CancellationToken ct)
    {
        var admin = await ProjectRules.GetSystemAdmin(_db, _session, ct);
        if (admin is null) return ServiceResult.Forbidden();
        var project = await _db.Projects.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null) return ServiceResult.NotFound("Không tìm thấy dự án.");
        var member = project.Members.SingleOrDefault(item =>
            item.Id == command.MemberId && item.IsActive);
        if (member is null) return ServiceResult.NotFound("Không tìm thấy thành viên đang hoạt động.");
        var removed = project.RemoveMember(member.AccountId);
        if (!removed.IsSuccess) return ServiceResult.Failure(removed.Message);
        await ProjectResourceRules.RevokeMemberWorkspacesAsync(_db, project.Id, member.AccountId, ct);
        var audit = AuditLog.Record(admin.Id, "ProjectMemberForceRemoved", "ProjectMember", member.Id);
        if (!audit.IsSuccess || audit.Data is null) return ServiceResult.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        if (member.Role != ProjectRole.Owner)
        {
            var notification = Notification.Create(
                member.AccountId,
                "Bạn đã bị gỡ khỏi dự án",
                $"Bạn đã bị gỡ khỏi dự án {project.Title}." +
                (string.IsNullOrWhiteSpace(command.Reason) ? string.Empty : $" Lý do: {command.Reason.Trim()}"),
                NotificationType.Warning);
            if (!notification.IsSuccess || notification.Data is null)
                return ServiceResult.Error(notification.Message);
            _db.Notifications.Add(notification.Data);
        }
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã gỡ thành viên khỏi dự án.");
    }
}
