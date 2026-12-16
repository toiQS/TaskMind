namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     School project topic details returned to teachers and students.
/// <para>VI: Thông tin chủ đề dự án của trường trả về cho giáo viên và học viên.</para>
/// </summary>
public sealed record ProjectTopicResult(Guid Id, string Title, string Description, DateOnly? Deadline, bool IsOpen);
