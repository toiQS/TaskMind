namespace TaskMind.ApplicationLayer.Models.Projects;

/// <summary>
///     Fields used to create or update a project, including visibility and description.
/// <para>VI: Tạo hoặc cập nhật dự án cùng phạm vi và thông tin mô tả.</para>
/// </summary>
public sealed record ProjectRequest(string Name, string Description, string Visibility, Guid? CourseId);
