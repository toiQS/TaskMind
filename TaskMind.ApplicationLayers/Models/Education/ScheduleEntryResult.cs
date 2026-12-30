namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     A class, appointment or interview schedule entry.
/// <para>VI: Sự kiện lịch học, lịch hẹn hoặc lịch phỏng vấn.</para>
/// </summary>
public sealed record ScheduleEntryResult(
    Guid Id,
    string Title,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Location,
    string Category,
    string Status = "Scheduled");
