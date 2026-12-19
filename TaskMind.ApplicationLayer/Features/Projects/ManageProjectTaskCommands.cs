using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Models.Projects;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record CreateProjectTaskCommand(Guid ProjectId, ProjectTaskRequest Request)
    : IRequest<ServiceResult<ProjectTaskResult>>;

public sealed record UpdateProjectTaskCommand(
    Guid ProjectId, Guid TaskId, ProjectTaskRequest Request)
    : IRequest<ServiceResult<ProjectTaskResult>>;

public sealed class ManageProjectTaskHandlers :
    IRequestHandler<CreateProjectTaskCommand, ServiceResult<ProjectTaskResult>>,
    IRequestHandler<UpdateProjectTaskCommand, ServiceResult<ProjectTaskResult>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public ManageProjectTaskHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<ProjectTaskResult>> Handle(
        CreateProjectTaskCommand command, CancellationToken ct)
    {
        if (!TryStatus(command.Request.Status, out var status))
            return ServiceResult<ProjectTaskResult>.Failure("Trạng thái công việc không hợp lệ.");
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null)
            return ServiceResult<ProjectTaskResult>.NotFound("Không tìm thấy dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManageProgress(_db, actor, project, ct))
            return ServiceResult<ProjectTaskResult>.Forbidden();
        if (command.Request.AssigneeId.HasValue &&
            !await ProjectRules.IsActiveProjectMember(_db,
                await GetAccount(command.Request.AssigneeId.Value, ct), project.Id, ct))
            return ServiceResult<ProjectTaskResult>.Failure(
                "Người được giao phải là thành viên đang hoạt động của dự án.");

        var created = ProjectTask.Create(
            project.Id, command.Request.Title, command.Request.Description, status,
            command.Request.AssigneeId, command.Request.DueDate);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<ProjectTaskResult>.Failure(created.Message);
        var audit = AuditLog.Record(actor!.Id, "ProjectTaskCreated", nameof(ProjectTask), created.Data.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<ProjectTaskResult>.Error(audit.Message);
        _db.ProjectTasks.Add(created.Data);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<ProjectTaskResult>.Success(ToResult(created.Data));
    }

    public async Task<ServiceResult<ProjectTaskResult>> Handle(
        UpdateProjectTaskCommand command, CancellationToken ct)
    {
        if (!TryStatus(command.Request.Status, out var status))
            return ServiceResult<ProjectTaskResult>.Failure("Trạng thái công việc không hợp lệ.");
        var project = await _db.Projects.SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null)
            return ServiceResult<ProjectTaskResult>.NotFound("Không tìm thấy dự án.");
        var task = await _db.ProjectTasks.SingleOrDefaultAsync(
            item => item.Id == command.TaskId && item.ProjectId == project.Id, ct);
        if (task is null)
            return ServiceResult<ProjectTaskResult>.NotFound("Không tìm thấy công việc dự án.");
        var actor = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManageProgress(_db, actor, project, ct))
            return ServiceResult<ProjectTaskResult>.Forbidden();
        if (command.Request.AssigneeId.HasValue &&
            !await ProjectRules.IsActiveProjectMember(_db,
                await GetAccount(command.Request.AssigneeId.Value, ct), project.Id, ct))
            return ServiceResult<ProjectTaskResult>.Failure(
                "Người được giao phải là thành viên đang hoạt động của dự án.");

        var updated = task.Update(
            command.Request.Title, command.Request.Description, status,
            command.Request.AssigneeId, command.Request.DueDate);
        if (!updated.IsSuccess)
            return ServiceResult<ProjectTaskResult>.Failure(updated.Message);
        var audit = AuditLog.Record(actor!.Id, "ProjectTaskUpdated", nameof(ProjectTask), task.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<ProjectTaskResult>.Error(audit.Message);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<ProjectTaskResult>.Success(ToResult(task));
    }

    private Task<Account?> GetAccount(Guid accountId, CancellationToken ct) =>
        _db.Accounts.SingleOrDefaultAsync(item => item.Id == accountId, ct);

    private static bool TryStatus(string? value, out ProjectTaskStatus status) =>
        Enum.TryParse(value, true, out status) && Enum.IsDefined(status);

    private static ProjectTaskResult ToResult(ProjectTask task) =>
        new(task.Id, task.Title, task.WorkflowStatus.ToString(), task.AssigneeId, task.DueDate);
}
