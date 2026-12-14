using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to mark a project milestone requirement complete or incomplete.</summary>
public sealed record SetProjectMilestoneRequirementCompletionCommand(
    Guid ProjectId,
    Guid MilestoneId,
    Guid RequirementId,
    bool IsCompleted)
    : IRequest<ServiceResult>;

/// <summary>Handles project progress workflows.</summary>
public sealed partial class ProjectProgressHandlers : IRequestHandler<SetProjectMilestoneRequirementCompletionCommand, ServiceResult>
{
    /// <summary>Processes the request to set project milestone requirement completion.</summary>
    public async Task<ServiceResult> Handle(
        SetProjectMilestoneRequirementCompletionCommand command,
        CancellationToken ct)
    {
        var project = await LoadProject(command.ProjectId, ct);
        if (project is null)
            return ServiceResult.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.IsActiveProjectMember(_db, actor, project.Id, ct))
            return ServiceResult.Forbidden("Chỉ thành viên đang hoạt động của dự án được cập nhật yêu cầu.");

        var result = project.SetMilestoneRequirementCompletion(
            actor!.Id, command.MilestoneId, command.RequirementId, command.IsCompleted);
        if (!result.IsSuccess)
            return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã cập nhật tiến độ yêu cầu.");
    }
}
