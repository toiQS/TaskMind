namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     School project topic details, deadline and enrollment state.
/// <para>VI: Thông tin chủ đề dự án trường học, hạn chót và trạng thái đăng ký.</para>
/// </summary>
public sealed record ProjectTopicRequest(string Title, string Description, DateOnly? Deadline, bool IsOpen);
