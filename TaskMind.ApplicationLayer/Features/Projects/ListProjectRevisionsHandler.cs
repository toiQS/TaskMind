using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the project revisions listing workflow.</summary>
public sealed class ListProjectRevisionsHandler
    : IRequestHandler<ListProjectRevisionsQuery, ServiceResult<ProjectRevisionPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ListProjectRevisionsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Retrieves data for the query to list project revisions.</summary>
    public async Task<ServiceResult<ProjectRevisionPageDto>> Handle(
        ListProjectRevisionsQuery query, CancellationToken ct)
    {
        if (!ProjectRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<ProjectRevisionPageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == query.ProjectId, ct);
        if (project is null) return ServiceResult<ProjectRevisionPageDto>.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectResourceRules.CanAccessRepository(_db, actor, project, ct))
            return ServiceResult<ProjectRevisionPageDto>.Forbidden();
        var repository = await _db.ProjectRepositories.AsNoTracking()
            .SingleOrDefaultAsync(item => item.ProjectId == project.Id, ct);
        if (repository is null)
            return ServiceResult<ProjectRevisionPageDto>.NotFound("Dự án chưa có kho tài nguyên.");
        var revisionsQuery = _db.ProjectRevisions.AsNoTracking()
            .Include(item => item.Files)
            .Include(item => item.Reviews)
            .Where(item => item.RepositoryId == repository.Id)
            .OrderByDescending(item => item.CreatedAtUtc)
            .ThenByDescending(item => item.Id);
        var total = await revisionsQuery.CountAsync(ct);
        var revisions = await revisionsQuery.Skip(skip).Take(query.PageSize).ToListAsync(ct);
        return ServiceResult<ProjectRevisionPageDto>.Success(new ProjectRevisionPageDto(
            revisions.Select(ProjectResourceMappings.ToDto).ToArray(),
            query.Page, query.PageSize, total));
    }
}
