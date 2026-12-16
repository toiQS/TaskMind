using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Handles the project retrieval workflow.</summary>
public sealed class GetProjectHandler : IRequestHandler<GetProjectQuery, ServiceResult<ProjectDto>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public GetProjectHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Retrieves data for the query to retrieve project.</summary>
    public async Task<ServiceResult<ProjectDto>> Handle(GetProjectQuery query, CancellationToken ct)
    {
        var project = await _db.Projects.AsNoTracking().Include(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == query.ProjectId, ct);
        if (project is null) return ServiceResult<ProjectDto>.NotFound("Không tìm thấy dự án.");
        var current = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanView(_db, current, project, ct))
            return ServiceResult<ProjectDto>.NotFound("Không tìm thấy dự án.");
        return ServiceResult<ProjectDto>.Success(ProjectRules.ToDto(project));
    }
}
