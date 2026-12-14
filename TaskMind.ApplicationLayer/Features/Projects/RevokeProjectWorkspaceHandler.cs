using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the project workspace revocation workflow.</summary>
public sealed class RevokeProjectWorkspaceHandler
    : IRequestHandler<RevokeProjectWorkspaceCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public RevokeProjectWorkspaceHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to revoke a project workspace.</summary>
    public async Task<ServiceResult> Handle(RevokeProjectWorkspaceCommand command, CancellationToken ct)
    {
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult.Forbidden();
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null) return ServiceResult.NotFound("Không tìm thấy dự án.");
        var repositoryId = await _db.ProjectRepositories.Where(item => item.ProjectId == project.Id)
            .Select(item => (Guid?)item.Id).SingleOrDefaultAsync(ct);
        if (!repositoryId.HasValue) return ServiceResult.NotFound("Dự án chưa có kho tài nguyên.");
        var workspace = await _db.LocalProjectWorkspaces.SingleOrDefaultAsync(item =>
            item.Id == command.WorkspaceId && item.RepositoryId == repositoryId.Value, ct);
        if (workspace is null) return ServiceResult.NotFound("Không tìm thấy vùng làm việc.");
        if (workspace.AccountId != actor.Id &&
            !await ProjectRules.CanManage(_db, actor, project, ct))
            return ServiceResult.Forbidden();
        workspace.Revoke();
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã thu hồi vùng làm việc.");
    }
}
