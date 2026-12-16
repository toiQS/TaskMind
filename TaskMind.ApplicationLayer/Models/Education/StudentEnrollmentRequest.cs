namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     Student identifier supplied when enrolling in a course.
/// <para>VI: Mã học viên được cung cấp khi ghi danh vào khóa học.</para>
/// </summary>
public sealed record StudentEnrollmentRequest(Guid StudentId);
