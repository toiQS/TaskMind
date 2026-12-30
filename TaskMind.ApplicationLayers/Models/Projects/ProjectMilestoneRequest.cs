namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Fields used to create or update a project milestone.
/// <para>VI: Tạo hoặc chỉnh sửa mốc tiến độ dự án.</para>
/// </summary>
public sealed record ProjectMilestoneRequest(string Name, string Description, DateOnly DueDate);
