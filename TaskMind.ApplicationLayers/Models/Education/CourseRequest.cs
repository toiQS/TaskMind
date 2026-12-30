namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     Fields used to create or update a course.
/// <para>VI: Tạo hoặc chỉnh sửa khóa học.</para>
/// </summary>
public sealed record CourseRequest(string Name, string Code, string Description, Guid? TeacherId);
