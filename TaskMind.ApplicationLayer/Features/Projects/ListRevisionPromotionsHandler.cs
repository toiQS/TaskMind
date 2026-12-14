using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the revision promotions listing workflow.</summary>
public sealed class ListRevisionPromotionsHandler
    : IRequestHandler<ListRevisionPromotionsQuery, ServiceResult<RevisionPromotionPageDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public ListRevisionPromotionsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Retrieves data for the query to list revision promotions.</summary>
    public async Task<ServiceResult<RevisionPromotionPageDto>> Handle(
        ListRevisionPromotionsQuery query, CancellationToken ct)
    {
        if (!ProjectRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<RevisionPromotionPageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == query.ProjectId, ct);
        if (project is null)
            return ServiceResult<RevisionPromotionPageDto>.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectResourceRules.CanAccessRepository(_db, actor, project, ct))
            return ServiceResult<RevisionPromotionPageDto>.Forbidden();
        var repositoryId = await _db.ProjectRepositories.Where(item => item.ProjectId == project.Id)
            .Select(item => (Guid?)item.Id).SingleOrDefaultAsync(ct);
        if (!repositoryId.HasValue)
            return ServiceResult<RevisionPromotionPageDto>.NotFound("Dự án chưa có kho tài nguyên.");
        var recordsQuery = _db.RevisionPromotions.AsNoTracking()
            .Where(item => item.RepositoryId == repositoryId.Value)
            .OrderByDescending(item => item.PromotedAtUtc);
        recordsQuery = recordsQuery.ThenByDescending(item => item.Id);
        var total = await recordsQuery.CountAsync(ct);
        var records = await recordsQuery.Skip(skip).Take(query.PageSize).ToListAsync(ct);
        return ServiceResult<RevisionPromotionPageDto>.Success(new RevisionPromotionPageDto(
            records.Select(item => new RevisionPromotionDto(
                item.RevisionId, item.Environment.ToString(),
                item.ResponsibleAccountId, item.PromotedAtUtc)).ToArray(),
            query.Page, query.PageSize, total));
    }
}
