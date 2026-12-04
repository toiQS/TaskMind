using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record CourseDto(
    Guid Id,
    string Name,
    Guid SchoolId,
    Guid TeacherId,
    string Status,
    IReadOnlyCollection<Guid> StudentIds,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record CoursePageDto(
    IReadOnlyCollection<CourseDto> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record CourseRequest(string Name);
public sealed record AssignCourseTeacherRequest(Guid TeacherId);
public sealed record CourseStudentRequest(Guid StudentId);

public sealed record ListCoursesQuery(Guid SchoolId, int Page, int PageSize)
    : IRequest<ServiceResult<CoursePageDto>>;
public sealed record CreateCourseCommand(Guid SchoolId, string Name, Guid TeacherId)
    : IRequest<ServiceResult<Guid>>;
public sealed record GetCourseQuery(Guid CourseId) : IRequest<ServiceResult<CourseDto>>;
public sealed record UpdateCourseCommand(Guid CourseId, string Name) : IRequest<ServiceResult>;
public sealed record AssignCourseTeacherCommand(Guid CourseId, Guid TeacherId) : IRequest<ServiceResult>;
public sealed record AddCourseStudentCommand(Guid CourseId, Guid StudentId) : IRequest<ServiceResult>;
public sealed record RemoveCourseStudentCommand(Guid CourseId, Guid StudentId) : IRequest<ServiceResult>;
public sealed record LinkCourseCommand(Guid ProjectId, Guid CourseId) : IRequest<ServiceResult>;
public sealed record UnlinkCourseCommand(Guid ProjectId, Guid CourseId) : IRequest<ServiceResult>;

public sealed class CourseManagementHandlers :
    IRequestHandler<ListCoursesQuery, ServiceResult<CoursePageDto>>,
    IRequestHandler<CreateCourseCommand, ServiceResult<Guid>>,
    IRequestHandler<GetCourseQuery, ServiceResult<CourseDto>>,
    IRequestHandler<UpdateCourseCommand, ServiceResult>,
    IRequestHandler<AssignCourseTeacherCommand, ServiceResult>,
    IRequestHandler<AddCourseStudentCommand, ServiceResult>,
    IRequestHandler<RemoveCourseStudentCommand, ServiceResult>,
    IRequestHandler<LinkCourseCommand, ServiceResult>,
    IRequestHandler<UnlinkCourseCommand, ServiceResult>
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

    public async Task<ServiceResult<CoursePageDto>> Handle(
        ListCoursesQuery query, CancellationToken ct)
    {
        if (query.Page < 1 || query.PageSize is < 1 or > 100)
            return ServiceResult<CoursePageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        var school = await _db.Schools.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == query.SchoolId, ct);
        if (school is null)
            return ServiceResult<CoursePageDto>.NotFound("Không tìm thấy cơ sở đào tạo.");

        var courses = _db.Courses.AsNoTracking()
            .Include(item => item.Students)
            .Where(item => item.SchoolId == query.SchoolId);
        var total = await courses.CountAsync(ct);
        var rows = await courses.OrderBy(item => item.Name).ThenBy(item => item.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .ToArrayAsync(ct);
        return ServiceResult<CoursePageDto>.Success(
            new CoursePageDto(rows.Select(ToDto).ToArray(), query.Page, query.PageSize, total));
    }

    public async Task<ServiceResult<Guid>> Handle(
        CreateCourseCommand command, CancellationToken ct)
    {
        if (!await CanManageCourseAsync(command.SchoolId, ct))
            return ServiceResult<Guid>.Forbidden("Bạn không có quyền tạo khoá học cho cơ sở đào tạo này.");

        var school = await _db.Schools.SingleOrDefaultAsync(item => item.Id == command.SchoolId, ct);
        var teacher = await _db.Teachers.SingleOrDefaultAsync(
            item => item.Id == command.TeacherId && item.IsActive, ct);
        if (school is null)
            return ServiceResult<Guid>.NotFound("Không tìm thấy cơ sở đào tạo.");
        if (teacher is null)
            return ServiceResult<Guid>.NotFound("Không tìm thấy giảng viên đang hoạt động.");

        var created = Course.Create(command.Name, teacher, school);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<Guid>.Failure(created.Message);

        _db.Courses.Add(created.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(created.Data.Id, "Tạo khoá học thành công.");
    }

    public async Task<ServiceResult<CourseDto>> Handle(
        GetCourseQuery query, CancellationToken ct)
    {
        var course = await _db.Courses.AsNoTracking()
            .Include(item => item.Students)
            .SingleOrDefaultAsync(item => item.Id == query.CourseId, ct);
        return course is null
            ? ServiceResult<CourseDto>.NotFound("Không tìm thấy khoá học.")
            : ServiceResult<CourseDto>.Success(ToDto(course));
    }

    public async Task<ServiceResult> Handle(
        UpdateCourseCommand command, CancellationToken ct)
    {
        var course = await _db.Courses.SingleOrDefaultAsync(item => item.Id == command.CourseId, ct);
        if (course is null)
            return ServiceResult.NotFound("Không tìm thấy khoá học.");
        if (!await CanManageCourseAsync(course.SchoolId, ct))
            return ServiceResult.Forbidden("Bạn không có quyền cập nhật khoá học này.");
        var updated = course.UpdateDetails(command.Name);
        if (!updated.IsSuccess)
            return ServiceResult.Failure(updated.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Cập nhật khoá học thành công.");
    }

    public async Task<ServiceResult> Handle(
        AssignCourseTeacherCommand command, CancellationToken ct)
    {
        var course = await _db.Courses.SingleOrDefaultAsync(item => item.Id == command.CourseId, ct);
        if (course is null)
            return ServiceResult.NotFound("Không tìm thấy khoá học.");
        if (!await CanManageCourseAsync(course.SchoolId, ct))
            return ServiceResult.Forbidden("Bạn không có quyền phân công giảng viên.");
        var teacher = await _db.Teachers.SingleOrDefaultAsync(
            item => item.Id == command.TeacherId && item.IsActive, ct);
        if (teacher is null)
            return ServiceResult.NotFound("Không tìm thấy giảng viên đang hoạt động.");
        var assigned = course.AssignTeacher(teacher);
        if (!assigned.IsSuccess)
            return ServiceResult.Failure(assigned.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Phân công giảng viên thành công.");
    }

    public async Task<ServiceResult> Handle(
        AddCourseStudentCommand command, CancellationToken ct)
    {
        var course = await _db.Courses.Include(item => item.Students)
            .SingleOrDefaultAsync(item => item.Id == command.CourseId, ct);
        if (course is null)
            return ServiceResult.NotFound("Không tìm thấy khoá học.");
        if (!await CanManageCourseAsync(course.SchoolId, ct))
            return ServiceResult.Forbidden("Bạn không có quyền thêm học viên.");
        var student = await _db.Students.SingleOrDefaultAsync(
            item => item.Id == command.StudentId && item.IsActive, ct);
        if (student is null)
            return ServiceResult.NotFound("Không tìm thấy học viên đang hoạt động.");
        var added = course.AddStudent(student);
        if (!added.IsSuccess)
            return ServiceResult.Failure(added.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Thêm học viên thành công.");
    }

    public async Task<ServiceResult> Handle(
        RemoveCourseStudentCommand command, CancellationToken ct)
    {
        var course = await _db.Courses.Include(item => item.Students)
            .SingleOrDefaultAsync(item => item.Id == command.CourseId, ct);
        if (course is null)
            return ServiceResult.NotFound("Không tìm thấy khoá học.");
        if (!await CanManageCourseAsync(course.SchoolId, ct))
            return ServiceResult.Forbidden("Bạn không có quyền xóa học viên.");
        var removed = course.RemoveStudent(command.StudentId);
        if (!removed.IsSuccess)
            return ServiceResult.Failure(removed.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Xóa học viên khỏi khoá học thành công.");
    }

    public async Task<ServiceResult> Handle(LinkCourseCommand command, CancellationToken ct)
    {
        var project = await _db.Projects.Include(item => item.Courses)
            .SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null)
            return ServiceResult.NotFound("Không tìm thấy dự án.");
        var account = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManage(_db, account, project, ct))
            return ServiceResult.Forbidden("Chỉ Owner, Project Manager hoặc quản trị viên sở hữu mới có thể liên kết khoá học.");

        var course = await _db.Courses.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == command.CourseId, ct);
        if (course is null)
            return ServiceResult.NotFound("Không tìm thấy khoá học.");
        var linked = project.LinkCourse(course);
        if (!linked.IsSuccess)
            return ServiceResult.Failure(linked.Message);

        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã liên kết khoá học với dự án.");
    }

    public async Task<ServiceResult> Handle(UnlinkCourseCommand command, CancellationToken ct)
    {
        var project = await _db.Projects.Include(item => item.Courses)
            .SingleOrDefaultAsync(item => item.Id == command.ProjectId, ct);
        if (project is null)
            return ServiceResult.NotFound("Không tìm thấy dự án.");
        var account = await ProjectRules.GetActiveAccount(_db, _session, ct);
        if (!await ProjectRules.CanManage(_db, account, project, ct))
            return ServiceResult.Forbidden("Chỉ Owner, Project Manager hoặc quản trị viên sở hữu mới có thể huỷ liên kết khoá học.");

        var unlinked = project.UnlinkCourse(command.CourseId);
        if (!unlinked.IsSuccess)
            return ServiceResult.Failure(unlinked.Message);

        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã huỷ liên kết khoá học khỏi dự án.");
    }
}
