namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     A task belonging to a project or milestone.
/// <para>VI: Công việc thuộc dự án hoặc mốc tiến độ.</para>
/// </summary>
public sealed record ProjectTaskResult(Guid Id, string Title, string Status, Guid? AssigneeId, DateOnly? DueDate);
