namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Project completion percentage and its milestone list.
/// <para>VI: Tiến độ và danh sách mốc của dự án.</para>
/// </summary>
public sealed record ProjectProgressResult(Guid ProjectId, int CompletionPercentage, IReadOnlyList<ProjectMilestoneResult> Milestones);
