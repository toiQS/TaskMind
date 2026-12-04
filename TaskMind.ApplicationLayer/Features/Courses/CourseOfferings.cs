using System.Globalization;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Courses;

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

public sealed record CourseOfferingListDto(IReadOnlyCollection<CourseOfferingDto> Items);
public sealed record CourseOfferingRequest(
    Guid CourseId,
    Guid TeacherId,
    string ScheduleDays,
    string StartTime,
    string EndTime,
    string Location,
    int Capacity);
public sealed record UpdateCourseOfferingRequest(
    string ScheduleDays,
    string StartTime,
    string EndTime,
    string Location,
    int Capacity);
public sealed record SetCourseOfferingRegistrationRequest(bool IsOpen);

public sealed record ListCourseOfferingsQuery(Guid SchoolId)
    : IRequest<ServiceResult<CourseOfferingListDto>>;
public sealed record CreateCourseOfferingCommand(Guid SchoolId, CourseOfferingRequest Request)
    : IRequest<ServiceResult<Guid>>;
public sealed record UpdateCourseOfferingCommand(
    Guid SchoolId,
    Guid OfferingId,
    UpdateCourseOfferingRequest Request)
    : IRequest<ServiceResult>;
public sealed record SetCourseOfferingRegistrationCommand(
    Guid SchoolId,
    Guid OfferingId,
    bool IsOpen)
    : IRequest<ServiceResult>;
public sealed record RegisterCourseOfferingCommand(Guid OfferingId)
    : IRequest<ServiceResult>;
public sealed record WithdrawCourseOfferingCommand(Guid OfferingId)
    : IRequest<ServiceResult>;

public sealed class CourseOfferingHandlers :
    IRequestHandler<ListCourseOfferingsQuery, ServiceResult<CourseOfferingListDto>>,
    IRequestHandler<CreateCourseOfferingCommand, ServiceResult<Guid>>,
    IRequestHandler<UpdateCourseOfferingCommand, ServiceResult>,
    IRequestHandler<SetCourseOfferingRegistrationCommand, ServiceResult>,
    IRequestHandler<RegisterCourseOfferingCommand, ServiceResult>,
    IRequestHandler<WithdrawCourseOfferingCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public CourseOfferingHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<CourseOfferingListDto>> Handle(
        ListCourseOfferingsQuery query,
        CancellationToken ct)
    {
        var school = await _db.Schools.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == query.SchoolId &&
                    item.IsVerified &&
                    item.Status == EntityStatus.Active,
            ct);
        if (school is null)
            return ServiceResult<CourseOfferingListDto>.NotFound("Không tìm thấy cơ sở đào tạo đang hoạt động.");

        var offerings = await _db.CourseOfferings.AsNoTracking()
            .Include(item => item.Enrollments)
            .Where(item => item.SchoolId == query.SchoolId)
            .OrderBy(item => item.ScheduleDays)
            .ThenBy(item => item.StartTime)
            .ToListAsync(ct);
        var courseIds = offerings.Select(item => item.CourseId).Distinct().ToArray();
        var courseNames = await _db.Courses.AsNoTracking()
            .Where(item => courseIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, ct);
        return ServiceResult<CourseOfferingListDto>.Success(new CourseOfferingListDto(
            offerings.Select(item => ToDto(item, courseNames[item.CourseId])).ToArray()));
    }

    public async Task<ServiceResult<Guid>> Handle(
        CreateCourseOfferingCommand command,
        CancellationToken ct)
    {
        var school = await _db.Schools.SingleOrDefaultAsync(item => item.Id == command.SchoolId, ct);
        if (school is null) return ServiceResult<Guid>.NotFound("Không tìm thấy cơ sở đào tạo.");
        if (!await CanManageSchool(school.Id, ct))
            return ServiceResult<Guid>.Forbidden();
        if (!TrySchedule(
                command.Request.ScheduleDays,
                command.Request.StartTime,
                command.Request.EndTime,
                out var days,
                out var start,
                out var end))
            return ServiceResult<Guid>.Failure("Ngày hoặc khung giờ học không hợp lệ.");

        var course = await _db.Courses.SingleOrDefaultAsync(
            item => item.Id == command.Request.CourseId && item.SchoolId == school.Id, ct);
        var teacher = await _db.Teachers.SingleOrDefaultAsync(
            item => item.Id == command.Request.TeacherId && item.SchoolId == school.Id, ct);
        if (course is null || teacher is null)
            return ServiceResult<Guid>.Failure("Môn học hoặc giảng viên không thuộc cơ sở đào tạo.");
        var offering = CourseOffering.Create(
            course, teacher, days, start, end, command.Request.Location, command.Request.Capacity);
        if (!offering.IsSuccess || offering.Data is null)
            return ServiceResult<Guid>.Failure(offering.Message);
        if (await HasScheduleConflict(offering.Data, null, ct))
            return ServiceResult<Guid>.Failure("Lịch học bị trùng giảng viên hoặc địa điểm.");

        _db.CourseOfferings.Add(offering.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(offering.Data.Id, "Đã tạo lịch mở lớp.");
    }

    public async Task<ServiceResult> Handle(UpdateCourseOfferingCommand command, CancellationToken ct)
    {
        var offering = await _db.CourseOfferings
            .Include(item => item.Enrollments)
            .SingleOrDefaultAsync(
                item => item.Id == command.OfferingId && item.SchoolId == command.SchoolId,
                ct);
        if (offering is null) return ServiceResult.NotFound("Không tìm thấy lớp học.");
        if (!await CanManageSchool(offering.SchoolId, ct)) return ServiceResult.Forbidden();
        if (!TrySchedule(
                command.Request.ScheduleDays,
                command.Request.StartTime,
                command.Request.EndTime,
                out var days,
                out var start,
                out var end))
            return ServiceResult.Failure("Ngày hoặc khung giờ học không hợp lệ.");

        var update = offering.UpdateSchedule(
            days, start, end, command.Request.Location, command.Request.Capacity);
        if (!update.IsSuccess) return ServiceResult.Failure(update.Message);
        if (await HasScheduleConflict(offering, offering.Id, ct))
            return ServiceResult.Failure("Lịch học bị trùng giảng viên hoặc địa điểm.");
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã cập nhật lịch học.");
    }

    public async Task<ServiceResult> Handle(
        SetCourseOfferingRegistrationCommand command,
        CancellationToken ct)
    {
        var offering = await _db.CourseOfferings.Include(item => item.Enrollments)
            .SingleOrDefaultAsync(
                item => item.Id == command.OfferingId && item.SchoolId == command.SchoolId,
                ct);
        if (offering is null) return ServiceResult.NotFound("Không tìm thấy lớp học.");
        if (!await CanManageSchool(offering.SchoolId, ct)) return ServiceResult.Forbidden();
        var result = offering.SetRegistrationOpen(command.IsOpen);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(command.IsOpen ? "Đã mở đăng ký lớp học." : "Đã đóng đăng ký lớp học.");
    }

    public async Task<ServiceResult> Handle(RegisterCourseOfferingCommand command, CancellationToken ct)
    {
        var offering = await _db.CourseOfferings.Include(item => item.Enrollments)
            .SingleOrDefaultAsync(item => item.Id == command.OfferingId, ct);
        if (offering is null) return ServiceResult.NotFound("Không tìm thấy lớp học.");
        if (!await _db.Schools.AnyAsync(item =>
                item.Id == offering.SchoolId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult.Forbidden("Cơ sở đào tạo hiện không hoạt động.");
        var account = await GetActiveAccount(ct);
        if (account is not Student student)
            return ServiceResult.Forbidden("Chỉ học viên đang hoạt động được đăng ký lớp.");
        var result = offering.Enroll(student);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        var enrollment = offering.Enrollments.Single(item => item.StudentId == student.Id);
        _db.Entry(enrollment).State = EntityState.Added;
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã đăng ký lớp học.");
    }

    public async Task<ServiceResult> Handle(WithdrawCourseOfferingCommand command, CancellationToken ct)
    {
        var offering = await _db.CourseOfferings.Include(item => item.Enrollments)
            .SingleOrDefaultAsync(item => item.Id == command.OfferingId, ct);
        if (offering is null) return ServiceResult.NotFound("Không tìm thấy lớp học.");
        var account = await GetActiveAccount(ct);
        if (account is not Student student)
            return ServiceResult.Forbidden("Chỉ học viên đang hoạt động được rút đăng ký lớp.");
        if (!offering.Enrollments.Any(item => item.StudentId == student.Id))
            return ServiceResult.NotFound("Học viên chưa đăng ký lớp học này.");
        var result = offering.Withdraw(student.Id);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã rút đăng ký lớp học.");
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
