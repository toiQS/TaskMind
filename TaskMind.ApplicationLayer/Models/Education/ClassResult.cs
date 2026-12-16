namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     A class or course group managed by a school or teacher.
/// <para>VI: Lớp học hoặc nhóm khóa học được quản lý bởi trường/giáo viên.</para>
/// </summary>
public sealed record ClassResult(Guid Id, string Name, string CourseName, int StudentCount, string Status);
