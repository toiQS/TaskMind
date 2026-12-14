using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the project workspace pull workflow.</summary>
public sealed class PullProjectWorkspaceHandler
    : IRequestHandler<PullProjectWorkspaceCommand, ServiceResult<ProjectWorkspaceSnapshotDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public PullProjectWorkspaceHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to pull project workspace.</summary>
    public async Task<ServiceResult<ProjectWorkspaceSnapshotDto>> Handle(
        PullProjectWorkspaceCommand command, CancellationToken ct)
    {
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult<ProjectWorkspaceSnapshotDto>.Forbidden();
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null) return ServiceResult<ProjectWorkspaceSnapshotDto>.NotFound("Không tìm thấy dự án.");
        if (await ProjectResourceRules.GetActiveMember(_db, project.Id, actor.Id, ct) is null)
            return ServiceResult<ProjectWorkspaceSnapshotDto>.Forbidden();
        var workspace = await _db.LocalProjectWorkspaces.SingleOrDefaultAsync(item =>
            item.Id == command.WorkspaceId && item.AccountId == actor.Id, ct);
        if (workspace is null || workspace.RepositoryId !=
            await _db.ProjectRepositories.Where(item => item.ProjectId == project.Id)
                .Select(item => item.Id).SingleOrDefaultAsync(ct))
            return ServiceResult<ProjectWorkspaceSnapshotDto>.NotFound("Không tìm thấy vùng làm việc.");
        if (workspace.WorkspaceStatus != LocalWorkspaceStatus.Active)
            return ServiceResult<ProjectWorkspaceSnapshotDto>.Forbidden("Vùng làm việc đã bị thu hồi.");
        var repository = await _db.ProjectRepositories.AsNoTracking()
            .Include(item => item.Environments)
            .SingleAsync(item => item.Id == workspace.RepositoryId, ct);
        var revisionId = repository.GetEnvironment(workspace.Environment)?.CurrentRevisionId;
        ProjectRevision? revision = null;
        if (revisionId.HasValue)
        {
            revision = await _db.ProjectRevisions.AsNoTracking()
                .Include(item => item.Files)
                .SingleOrDefaultAsync(item => item.Id == revisionId.Value, ct);
            if (revision is null)
                return ServiceResult<ProjectWorkspaceSnapshotDto>.Error("Môi trường trỏ tới revision không tồn tại.");
        }
        workspace.Sync(revisionId);
        var response = new ProjectWorkspaceSnapshotDto(
            ProjectResourceMappings.ToDto(workspace),
            revision?.Id,
            revision?.ManifestHash,
            revision?.IsRedacted ?? false,
            revision is null || revision.IsRedacted
                ? Array.Empty<RevisionFileEntryInput>()
                : revision.Files.Select(ProjectResourceMappings.ToInput).ToArray());
        await _db.SaveChangesAsync(ct);
        return ServiceResult<ProjectWorkspaceSnapshotDto>.Success(response);
    }
}
