using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record GetProjectRevisionQuery(Guid ProjectId, Guid RevisionId)
    : IRequest<ServiceResult<ProjectRevisionDto>>;

public sealed class GetProjectRevisionHandler
    : IRequestHandler<GetProjectRevisionQuery, ServiceResult<ProjectRevisionDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public GetProjectRevisionHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<ProjectRevisionDto>> Handle(
        GetProjectRevisionQuery query, CancellationToken ct)
    {
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == query.ProjectId, ct);
        if (project is null)
            return ServiceResult<ProjectRevisionDto>.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanView(_db, actor, project, ct))
            return ServiceResult<ProjectRevisionDto>.Forbidden();
        var revision = await _db.ProjectRevisions.AsNoTracking()
            .Include(item => item.Files)
            .Include(item => item.Reviews)
            .SingleOrDefaultAsync(item =>
                item.Id == query.RevisionId && item.ProjectId == project.Id, ct);
        return revision is null
            ? ServiceResult<ProjectRevisionDto>.NotFound("Không tìm thấy bản sửa đổi.")
            : ServiceResult<ProjectRevisionDto>.Success(ProjectResourceMappings.ToDto(revision));
    }
}
