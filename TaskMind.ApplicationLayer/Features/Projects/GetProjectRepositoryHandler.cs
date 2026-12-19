using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the project repository retrieval workflow.</summary>
public sealed class GetProjectRepositoryHandler
    : IRequestHandler<GetProjectRepositoryQuery, ServiceResult<ProjectRepositoryDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public GetProjectRepositoryHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Retrieves data for the query to retrieve project repository.</summary>
    public async Task<ServiceResult<ProjectRepositoryDto>> Handle(GetProjectRepositoryQuery query, CancellationToken ct)
    {
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == query.ProjectId, ct);
        if (project is null) return ServiceResult<ProjectRepositoryDto>.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectResourceRules.CanAccessRepository(_db, actor, project, ct))
            return ServiceResult<ProjectRepositoryDto>.Forbidden();
        var repository = await _db.ProjectRepositories.AsNoTracking()
            .Include(item => item.Environments)
            .SingleOrDefaultAsync(item => item.ProjectId == project.Id, ct);
        if (repository is null)
            return ServiceResult<ProjectRepositoryDto>.NotFound("Dự án chưa có kho tài nguyên.");
        var revisions = await _db.ProjectRevisions.AsNoTracking()
            .Include(item => item.Files)
            .Where(item => item.RepositoryId == repository.Id)
            .ToListAsync(ct);
        return ServiceResult<ProjectRepositoryDto>.Success(new ProjectRepositoryDto(
            repository.Id,
            repository.ProjectId,
            repository.StorageProvider.ToString(),
            repository.StorageRootRef,
            repository.GetTotalSize(revisions),
            repository.Environments.Select(item =>
                new ProjectEnvironmentDto(item.Id, item.Environment.ToString(),
                    item.RepositoryPath, item.Branch, item.CurrentRevisionId, item.IsConfigured)).ToArray()));
    }
}
