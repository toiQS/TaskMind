using Microsoft.EntityFrameworkCore;
using System.Globalization;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Courses;

/// <summary>Describes a scheduled course offering, including enrollment and registration state.</summary>
public sealed record CourseOfferingDto(
    Guid Id,
    Guid CourseId,
    string CourseName,
    Guid SchoolId,
    Guid TeacherId,
    string ScheduleDays,
    string StartTime,
    string EndTime,
    string Location,
    int Capacity,
    int EnrolledCount,
    bool IsRegistrationOpen);

/// <summary>Contains course offerings available at a school.</summary>
public sealed record CourseOfferingListDto(IReadOnlyCollection<CourseOfferingDto> Items);

/// <summary>Supplies the course, instructor, schedule, location, and capacity for a new offering.</summary>
public sealed record CourseOfferingRequest(
    Guid CourseId,
    Guid TeacherId,
    string ScheduleDays,
    string StartTime,
    string EndTime,
    string Location,
    int Capacity);

/// <summary>Supplies the schedule, location, and capacity changes for an offering.</summary>
public sealed record UpdateCourseOfferingRequest(
    string ScheduleDays,
    string StartTime,
    string EndTime,
    string Location,
    int Capacity);

/// <summary>Specifies whether registration for a course offering should be open.</summary>
public sealed record SetCourseOfferingRegistrationRequest(bool IsOpen);

/// <summary>Handles management and enrollment operations for school course offerings.</summary>
public sealed partial class CourseOfferingHandlers
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public CourseOfferingHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }













    private async Task<bool> CanManageSchool(Guid schoolId, CancellationToken ct)
    {
        var account = await GetActiveAccount(ct);
        return account is AdminSchool adminSchool && adminSchool.SchoolId == schoolId &&
               await _db.Schools.AnyAsync(item =>
                   item.Id == schoolId && item.IsVerified && item.Status == EntityStatus.Active, ct);
    }

    private async Task<Account?> GetActiveAccount(CancellationToken ct)
    {
        var id = _session.GetUserId();
        if (!id.HasValue || id.Value == Guid.Empty) return null;
        var account = await _db.Accounts.SingleOrDefaultAsync(item => item.Id == id.Value, ct);
        return account is { IsVerified: true, Status: EntityStatus.Active } ? account : null;
    }

    private async Task<bool> HasScheduleConflict(
        CourseOffering offering,
        Guid? exceptId,
        CancellationToken ct)
    {
        var existing = await _db.CourseOfferings.AsNoTracking()
            .Where(item => item.SchoolId == offering.SchoolId &&
                           (!exceptId.HasValue || item.Id != exceptId.Value))
            .ToListAsync(ct);
        return existing.Any(offering.ConflictsWith);
    }

    private static bool TrySchedule(
        string? daysText,
        string? startText,
        string? endText,
        out CourseScheduleDays days,
        out TimeOnly start,
        out TimeOnly end)
    {
        days = CourseScheduleDays.None;
        start = default;
        end = default;
        return Enum.TryParse(daysText, true, out days) &&
               days != CourseScheduleDays.None &&
               (days & ~CourseScheduleDays.All) == 0 &&
               TimeOnly.TryParse(startText, CultureInfo.InvariantCulture, out start) &&
               TimeOnly.TryParse(endText, CultureInfo.InvariantCulture, out end) &&
               start < end;
    }

    private static CourseOfferingDto ToDto(CourseOffering item, string courseName) => new(
        item.Id,
        item.CourseId,
        courseName,
        item.SchoolId,
        item.TeacherId,
        item.ScheduleDays.ToString(),
        item.StartTime.ToString("HH:mm", CultureInfo.InvariantCulture),
        item.EndTime.ToString("HH:mm", CultureInfo.InvariantCulture),
        item.Location,
        item.Capacity,
        item.Enrollments.Count,
        item.IsRegistrationOpen);
}
