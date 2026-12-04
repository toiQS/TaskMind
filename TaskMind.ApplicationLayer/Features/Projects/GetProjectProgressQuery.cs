using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record GetProjectProgressQuery(Guid ProjectId)
    : IRequest<ServiceResult<ProjectProgressDto>>;

public sealed partial class ProjectProgressHandlers : IRequestHandler<GetProjectProgressQuery, ServiceResult<ProjectProgressDto>>
{
    public async Task<ServiceResult<ProjectProgressDto>> Handle(
        GetProjectProgressQuery query,
        CancellationToken ct)
    {
        var project = await LoadProject(query.ProjectId, ct);
        if (project is null)
            return ServiceResult<ProjectProgressDto>.NotFound("Không tìm thấy dự án.");
        var account = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanView(_db, account, project, ct))
            return ServiceResult<ProjectProgressDto>.Forbidden();

        return ServiceResult<ProjectProgressDto>.Success(new ProjectProgressDto(
            project.Id,
            project.ProgressPercent,
            project.Milestones.OrderBy(item => item.DueAtUtc).ThenBy(item => item.Id)
                .Select(ToDto).ToArray()));
    }
}
