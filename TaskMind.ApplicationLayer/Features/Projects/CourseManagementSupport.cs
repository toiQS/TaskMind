using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Carries course data returned by application operations.</summary>
public sealed record CourseDto(
    Guid Id,
    string Name,
    Guid SchoolId,
    Guid TeacherId,
    string Status,
    IReadOnlyCollection<Guid> StudentIds,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

/// <summary>Represents a paginated result containing course records.</summary>
public sealed record CoursePageDto(
    IReadOnlyCollection<CourseDto> Items,
    int Page,
    int PageSize,
    int TotalCount);

/// <summary>Carries the course name used when creating a course.</summary>
public sealed record CourseRequest(string Name);

/// <summary>Carries the fields required to assign a teacher to a course.</summary>
public sealed record AssignCourseTeacherRequest(Guid TeacherId);

/// <summary>Carries the student identifier used for course enrollment.</summary>
public sealed record CourseStudentRequest(Guid StudentId);

/// <summary>Handles course management workflows.</summary>
public sealed partial class CourseManagementHandlers
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public CourseManagementHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    private async Task<bool> CanManageCourseAsync(Guid schoolId, CancellationToken ct)
    {
        var accountId = _session.GetUserId();
        if (!accountId.HasValue)
            return false;

        var account = await _db.Accounts.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == accountId.Value, ct);
        if (account is null)
            return false;
        if (account.Role == AccountRole.Admin)
            return true;
        if (account.Role == AccountRole.AdminSchool)
        {
            var admin = await _db.AdminSchools.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == accountId.Value, ct);
            return admin is { IsVerified: true } && admin.SchoolId == schoolId;
        }
        if (account.Role == AccountRole.Teacher)
        {
            var teacher = await _db.Teachers.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == accountId.Value && item.IsActive, ct);
            return teacher is not null && teacher.SchoolId == schoolId;
        }
        return false;
    }

    private static CourseDto ToDto(Course course) => new(
        course.Id,
        course.Name,
        course.SchoolId,
        course.TeacherId,
        course.Status.ToString(),
        course.StudentIds,
        course.CreateAt,
        course.UpdateAt);


















}
