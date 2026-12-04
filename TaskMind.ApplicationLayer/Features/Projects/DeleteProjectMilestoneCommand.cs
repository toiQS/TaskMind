using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record DeleteProjectMilestoneCommand(Guid ProjectId, Guid MilestoneId)
    : IRequest<ServiceResult>;

public sealed partial class ProjectProgressHandlers : IRequestHandler<DeleteProjectMilestoneCommand, ServiceResult>
{
    public async Task<ServiceResult> Handle(
        DeleteProjectMilestoneCommand command,
        CancellationToken ct)
    {
        var project = await LoadProject(command.ProjectId, ct);
        if (project is null)
            return ServiceResult.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManageProgress(_db, actor, project, ct))
            return ServiceResult.Forbidden();

        var result = project.RemoveMilestone(actor!.Id, command.MilestoneId);
        if (!result.IsSuccess)
            return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã xóa giai đoạn dự án.");
    }
}
