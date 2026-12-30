namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Details of a personal, course or organization project.
/// <para>VI: Thông tin dự án cá nhân, lớp học hoặc tổ chức.</para>
/// </summary>
public sealed record ProjectResult(
    Guid Id,
    string Name,
    string Description,
    string Status,
    string OwnerName,
    DateTimeOffset UpdatedAt);
