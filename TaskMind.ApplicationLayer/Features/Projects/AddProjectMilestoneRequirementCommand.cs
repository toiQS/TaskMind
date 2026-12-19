using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to add a project milestone requirement.</summary>
public sealed record AddProjectMilestoneRequirementCommand(
    Guid ProjectId,
    Guid MilestoneId,
    AddProjectMilestoneRequirementRequest Request)
    : IRequest<ServiceResult<Guid>>;

/// <summary>Handles project progress workflows.</summary>
public sealed partial class ProjectProgressHandlers : IRequestHandler<AddProjectMilestoneRequirementCommand, ServiceResult<Guid>>
{
    /// <summary>Processes the request to add a project milestone requirement.</summary>
    public async Task<ServiceResult<Guid>> Handle(
        AddProjectMilestoneRequirementCommand command,
        CancellationToken ct)
    {
        var project = await LoadProject(command.ProjectId, ct);
        if (project is null)
            return ServiceResult<Guid>.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManageProgress(_db, actor, project, ct))
            return ServiceResult<Guid>.Forbidden();

        var result = project.AddMilestoneRequirement(
            actor!.Id,
            command.MilestoneId,
            command.Request.Title,
            command.Request.Weight,
            command.Request.AssigneeAccountId);
        if (!result.IsSuccess || result.Data is null)
            return ServiceResult<Guid>.Failure(result.Message);
        if (command.Request.IsCompleted)
        {
            var completion = project.SetMilestoneRequirementCompletion(
                actor!.Id, command.MilestoneId, result.Data.Id, true);
            if (!completion.IsSuccess)
                return ServiceResult<Guid>.Failure(completion.Message);
        }
        _db.Entry(result.Data).State = EntityState.Added;
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(result.Data.Id, "Đã thêm yêu cầu vào giai đoạn.");
    }
}
