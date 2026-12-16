namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     Course offering schedule and enrollment window for a term.
/// <para>VI: Lịch mở khóa học và khoảng thời gian ghi danh trong học kỳ.</para>
/// </summary>
public sealed record CourseOfferingRequest(Guid CourseId, string Term, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity);
