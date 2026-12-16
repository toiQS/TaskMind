using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to remove a project milestone requirement.</summary>
public sealed record RemoveProjectMilestoneRequirementCommand(
    Guid ProjectId,
    Guid MilestoneId,
    Guid RequirementId)
    : IRequest<ServiceResult>;

/// <summary>Handles project progress workflows.</summary>
public sealed partial class ProjectProgressHandlers : IRequestHandler<RemoveProjectMilestoneRequirementCommand, ServiceResult>
{
    /// <summary>Processes the request to remove a project milestone requirement.</summary>
    public async Task<ServiceResult> Handle(
        RemoveProjectMilestoneRequirementCommand command,
        CancellationToken ct)
    {
        var project = await LoadProject(command.ProjectId, ct);
        if (project is null)
            return ServiceResult.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManageProgress(_db, actor, project, ct))
            return ServiceResult.Forbidden();

        var result = project.RemoveMilestoneRequirement(
            actor!.Id, command.MilestoneId, command.RequirementId);
        if (!result.IsSuccess)
            return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã xóa yêu cầu khỏi giai đoạn.");
    }
}
