namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     Public details returned for a scheduled course offering.
/// <para>VI: Thông tin công khai trả về cho một đợt mở khóa học.</para>
/// </summary>
public sealed record CourseOfferingResult(Guid Id, Guid CourseId, string CourseName, string Term, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity, bool IsRegistrationOpen);
