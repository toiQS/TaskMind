using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles project departure requests.</summary>
public sealed class LeaveProjectHandler : IRequestHandler<LeaveProjectCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public LeaveProjectHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to leave project.</summary>
    public async Task<ServiceResult> Handle(LeaveProjectCommand command, CancellationToken ct)
    {
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult.Forbidden();
        var project = await _db.Projects.Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null) return ServiceResult.NotFound("Không tìm thấy dự án.");
        var membership = project.Members.SingleOrDefault(item =>
            item.Id == command.MemberId && item.IsActive);
        if (membership is null) return ServiceResult.NotFound("Không tìm thấy thành viên đang hoạt động.");
        if (membership.AccountId != actor.Id)
            return ServiceResult.Forbidden("Bạn chỉ có thể tự rời khỏi dự án bằng tài khoản hiện tại.");
        var result = project.RemoveMember(actor.Id);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        var audit = AuditLog.Record(actor.Id, "ProjectMemberLeft", "ProjectMember", membership.Id);
        if (!audit.IsSuccess || audit.Data is null) return ServiceResult.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        await ProjectResourceRules.RevokeMemberWorkspacesAsync(_db, project.Id, actor.Id, ct);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã rời dự án.");
    }
}
