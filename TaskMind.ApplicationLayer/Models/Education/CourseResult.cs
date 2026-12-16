namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     A subject or course available for student enrollment.
/// <para>VI: Môn học hoặc khóa học được mở cho học viên đăng ký.</para>
/// </summary>
public sealed record CourseResult(Guid Id, string Name, string Code, string TeacherName, string Status);
