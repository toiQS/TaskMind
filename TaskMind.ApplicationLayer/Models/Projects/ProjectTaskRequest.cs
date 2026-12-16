namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Fields used to create or update a project task.
/// <para>VI: Tạo hoặc cập nhật công việc dự án.</para>
/// </summary>
public sealed record ProjectTaskRequest(string Title, string Description, Guid? AssigneeId, DateOnly? DueDate, string Status);
