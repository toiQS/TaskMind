namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Requirement details and completion state for a project milestone.
/// <para>VI: Thông tin yêu cầu và trạng thái hoàn thành của cột mốc dự án.</para>
/// </summary>
public sealed record ProjectMilestoneRequirementRequest(string Title, bool IsComplete);
