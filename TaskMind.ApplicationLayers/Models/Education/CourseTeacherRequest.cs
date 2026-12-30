namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     Identifier of the teacher assigned to a course.
/// <para>VI: Mã giáo viên được phân công cho khóa học.</para>
/// </summary>
public sealed record CourseTeacherRequest(Guid TeacherId);
