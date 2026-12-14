using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to create a project milestone.</summary>
public sealed record CreateProjectMilestoneCommand(
    Guid ProjectId,
    CreateProjectMilestoneRequest Request)
    : IRequest<ServiceResult<Guid>>;

/// <summary>Handles project progress workflows.</summary>
public sealed partial class ProjectProgressHandlers : IRequestHandler<CreateProjectMilestoneCommand, ServiceResult<Guid>>
{
    /// <summary>Processes the request to create a project milestone.</summary>
    public async Task<ServiceResult<Guid>> Handle(
        CreateProjectMilestoneCommand command,
        CancellationToken ct)
    {
        var project = await LoadProject(command.ProjectId, ct);
        if (project is null)
            return ServiceResult<Guid>.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManageProgress(_db, actor, project, ct))
            return ServiceResult<Guid>.Forbidden();

        var result = project.AddMilestone(
            actor!.Id,
            command.Request.Title,
            command.Request.DueAtUtc,
            command.Request.Requirements?.Select(item =>
                new ProjectMilestoneRequirementInput(item.Title, item.Weight, item.AssigneeAccountId)));
        if (!result.IsSuccess || result.Data is null)
            return ServiceResult<Guid>.Failure(result.Message);

        _db.Entry(result.Data).State = EntityState.Added;
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(result.Data.Id, "Đã tạo giai đoạn dự án.");
    }
}
