namespace TaskMind.ApplicationLayer.Models.Education;

/// <summary>
///     Fields used to create or update a schedule entry.
/// <para>VI: Tạo hoặc cập nhật một sự kiện lịch.</para>
/// </summary>
public sealed record ScheduleEntryRequest(string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Location, string Category, Guid? RelatedEntityId);
