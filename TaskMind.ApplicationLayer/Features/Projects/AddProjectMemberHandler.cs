using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the project member addition workflow.</summary>
public sealed class AddProjectMemberHandler : IRequestHandler<AddProjectMemberCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public AddProjectMemberHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to add a project member.</summary>
    public async Task<ServiceResult> Handle(AddProjectMemberCommand command, CancellationToken ct)
    {
        if (!ProjectRules.TryEnum(command.Role, out ProjectRole? role) || !role.HasValue ||
            role.Value == ProjectRole.Owner)
            return ServiceResult.Failure("Vai trò thành viên dự án không hợp lệ.");
        var project = await _db.Projects.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null) return ServiceResult.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.IsProjectOwner(_db, actor, project.Id, ct))
            return ServiceResult.Forbidden("Chỉ Owner của dự án mới có thể thêm thành viên.");
        var target = await _db.Accounts.SingleOrDefaultAsync(item =>
            item.Id == command.AccountId &&
            item.IsVerified &&
            item.Status == EntityStatus.Active, ct);
        if (target is null || !await ProjectRules.IsEligibleMember(_db, target, project, ct))
            return ServiceResult.Failure("Tài khoản thành viên không tồn tại, không hoạt động hoặc không thuộc phạm vi dự án.");
        var existingMember = project.Members.SingleOrDefault(item =>
            item.AccountId == target.Id && item.IsActive);
        var added = project.AssignMember(target.Id, role.Value);
        if (!added.IsSuccess) return ServiceResult.Failure(added.Message);
        var activeMember = project.Members.SingleOrDefault(item =>
            item.AccountId == target.Id && item.IsActive);
        if (activeMember is null)
            return ServiceResult.Error("Không tìm thấy bản ghi thành viên sau khi cập nhật dự án.");
        var audit = AuditLog.Record(
            actor!.Id,
            existingMember is null ? "ProjectMemberAdded" : "ProjectMemberRoleChanged",
            "ProjectMember",
            activeMember.Id);
        if (!audit.IsSuccess || audit.Data is null) return ServiceResult.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        var notification = Notification.Create(
            target.Id,
            existingMember is null ? "Bạn đã được thêm vào dự án" : "Vai trò dự án đã thay đổi",
            existingMember is null
                ? $"Bạn đã được thêm vào dự án {project.Title} với vai trò {role.Value}."
                : $"Vai trò của bạn trong dự án {project.Title} đã được đổi thành {role.Value}.",
            existingMember is null ? NotificationType.Success : NotificationType.System);
        if (!notification.IsSuccess || notification.Data is null)
            return ServiceResult.Error(notification.Message);
        _db.Notifications.Add(notification.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(existingMember is null
            ? "Đã thêm thành viên vào dự án."
            : "Thành viên đã tồn tại; vai trò được cập nhật theo yêu cầu.");
    }
}
