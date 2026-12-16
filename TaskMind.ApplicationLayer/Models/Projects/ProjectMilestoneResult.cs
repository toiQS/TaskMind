namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     A milestone and its progress state in a project.
/// <para>VI: Mốc tiến độ của dự án.</para>
/// </summary>
public sealed record ProjectMilestoneResult(Guid Id, string Name, DateOnly DueDate, string Status, int CompletionPercentage);
