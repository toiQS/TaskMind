using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to update a project milestone.</summary>
public sealed record UpdateProjectMilestoneCommand(
    Guid ProjectId,
    Guid MilestoneId,
    UpdateProjectMilestoneRequest Request)
    : IRequest<ServiceResult>;

/// <summary>Handles project progress workflows.</summary>
public sealed partial class ProjectProgressHandlers : IRequestHandler<UpdateProjectMilestoneCommand, ServiceResult>
{
    /// <summary>Processes the request to update a project milestone.</summary>
    public async Task<ServiceResult> Handle(
        UpdateProjectMilestoneCommand command,
        CancellationToken ct)
    {
        var project = await LoadProject(command.ProjectId, ct);
        if (project is null)
            return ServiceResult.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManageProgress(_db, actor, project, ct))
            return ServiceResult.Forbidden();

        var result = project.UpdateMilestone(
            actor!.Id, command.MilestoneId, command.Request.Title, command.Request.DueAtUtc);
        if (!result.IsSuccess)
            return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã cập nhật giai đoạn dự án.");
    }
}
