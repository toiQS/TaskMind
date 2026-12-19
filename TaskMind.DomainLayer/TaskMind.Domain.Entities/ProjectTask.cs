using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

[Index(nameof(ProjectId), nameof(WorkflowStatus))]
public sealed class ProjectTask : AggregateRoot
{
    public Guid ProjectId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(ProjectId))]
    public Project Project { get; private set; } = null!;
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public ProjectTaskStatus WorkflowStatus { get; private set; } = ProjectTaskStatus.Pending;
    public Guid? AssigneeId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(AssigneeId))]
    public Account? Assignee { get; private set; }
    public DateOnly? DueDate { get; private set; }

    private ProjectTask() { }

    private ProjectTask(
        Guid projectId, string title, string description, ProjectTaskStatus status,
        Guid? assigneeId, DateOnly? dueDate)
    {
        ProjectId = projectId;
        Title = title.Trim();
        Description = description?.Trim() ?? string.Empty;
        WorkflowStatus = status;
        AssigneeId = assigneeId;
        DueDate = dueDate;
    }

    public static Result<ProjectTask> Create(
        Guid projectId,
        string title,
        string? description,
        ProjectTaskStatus status,
        Guid? assigneeId,
        DateOnly? dueDate)
    {
        if (projectId == Guid.Empty)
            return Result<ProjectTask>.Failure("ProjectId không hợp lệ.");
        if (!IsValid(title, description, status, assigneeId))
            return Result<ProjectTask>.Failure("Thông tin công việc dự án không hợp lệ.");
        return Result<ProjectTask>.Success(new ProjectTask(
            projectId, title, description ?? string.Empty, status, assigneeId, dueDate));
    }

    public Result Update(
        string title,
        string? description,
        ProjectTaskStatus status,
        Guid? assigneeId,
        DateOnly? dueDate)
    {
        if (!IsValid(title, description, status, assigneeId))
            return Result.Failure("Thông tin công việc dự án không hợp lệ.");
        Title = title.Trim();
        Description = description?.Trim() ?? string.Empty;
        WorkflowStatus = status;
        AssigneeId = assigneeId;
        DueDate = dueDate;
        return Result.Success();
    }

    private static bool IsValid(
        string? title, string? description, ProjectTaskStatus status, Guid? assigneeId) =>
        !string.IsNullOrWhiteSpace(title) && title.Trim().Length <= 200 &&
        (description?.Length ?? 0) <= 4000 &&
        Enum.IsDefined(status) &&
        assigneeId != Guid.Empty;
}
