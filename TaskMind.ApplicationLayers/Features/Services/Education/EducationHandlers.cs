using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.SchoolGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Education;

internal static class EducationSupport
{
    public static ServiceResult WithoutData<T>(ServiceResult<T> result) =>
        result.Status switch
        {
            ResultStatus.Success => ServiceResult.Success(result.Message),
            ResultStatus.NotFound => ServiceResult.NotFound(result.Message),
            ResultStatus.Failed => ServiceResult.Failure(result.Message),
            ResultStatus.Unauthorized => ServiceResult.Unauthorized(result.Message),
            ResultStatus.Forbidden => ServiceResult.Forbidden(result.Message),
            ResultStatus.Conflict => ServiceResult.Conflict(result.Message),
            _ => ServiceResult.Error(result.Message)
        };

    public static ServiceResult<TOut> Map<TIn, TOut>(ServiceResult<TIn> result, Func<TIn, TOut> map)
    {
        if (result.IsSuccess)
            return ServiceResult<TOut>.Success(map(result.Data!));

        return result.Status switch
        {
            ResultStatus.NotFound => ServiceResult<TOut>.NotFound(result.Message),
            ResultStatus.Failed => ServiceResult<TOut>.Failure(result.Message),
            ResultStatus.Unauthorized => ServiceResult<TOut>.Unauthorized(result.Message),
            ResultStatus.Forbidden => ServiceResult<TOut>.Forbidden(result.Message),
            ResultStatus.Conflict => ServiceResult<TOut>.Conflict(result.Message),
            _ => ServiceResult<TOut>.Error(result.Message)
        };
    }

    public static async Task<bool> IsActiveSchoolMemberAsync(
        IApplicationDbContext db, Guid schoolId, Guid userId, CancellationToken ct) =>
        await db.Schools.AnyAsync(s => s.Id == schoolId && s.Status == EntityStatus.Active &&
            s.IsVerified && s.Members.Any(m => m.UserId == userId && m.Status == EntityStatus.Active), ct);

    public static async Task<bool> IsActiveSchoolMemberAsync(
        IApplicationDbContext db, Guid schoolId, Guid userId, bool allowStudent, CancellationToken ct) =>
        await db.Schools.AnyAsync(s => s.Id == schoolId && s.Status == EntityStatus.Active &&
            s.IsVerified && s.Members.Any(m => m.UserId == userId && m.Status == EntityStatus.Active &&
                (allowStudent || m.Role != SchoolRole.Student)), ct);

    public static async Task<bool> IsActiveSchoolAdminAsync(
        IApplicationDbContext db, Guid schoolId, Guid userId, CancellationToken ct) =>
        await db.Schools.AnyAsync(s => s.Id == schoolId &&
            s.Status == EntityStatus.Active && s.IsVerified &&
            s.Members.Any(m => m.UserId == userId && m.Status == EntityStatus.Active &&
                m.Role == SchoolRole.Admin), ct);

    public static async Task<Guid?> FindDepartmentSchoolIdAsync(
        IApplicationDbContext db, Guid departmentId, CancellationToken ct) =>
        await db.SchoolDepartments.Where(d => d.Id == departmentId)
            .Select(d => (Guid?)d.SchoolId).SingleOrDefaultAsync(ct);

    public static async Task<Guid?> FindRoomSchoolIdAsync(
        IApplicationDbContext db, Guid classRoomId, CancellationToken ct) =>
        await db.ClassRooms.Where(r => r.Id == classRoomId)
            .Select(r => (Guid?)r.Subject.SchoolDepartment.SchoolId).SingleOrDefaultAsync(ct);

    public static async Task<bool> CanAccessRoomAsync(
        IApplicationDbContext db, Guid classRoomId, Guid userId, CancellationToken ct)
    {
        var schoolId = await FindRoomSchoolIdAsync(db, classRoomId, ct);
        if (schoolId is null || !await IsActiveSchoolMemberAsync(db, schoolId.Value, userId, true, ct))
            return false;

        return await db.ClassRooms.AnyAsync(r => r.Id == classRoomId &&
            (r.Subject.SchoolDepartment.School.Members.Any(m => m.UserId == userId &&
                 m.Status == EntityStatus.Active && m.Role != SchoolRole.Student) ||
             r.Students.Any(m =>
                 m.ClassManagementMember.SchoolMember.UserId == userId &&
                 m.ClassManagementMember.SchoolMember.Status == EntityStatus.Active &&
                 m.ClassManagementMember.Status == EntityStatus.Active)), ct);
    }

    public static async Task<bool> CanManageRoomAsync(
        IApplicationDbContext db, Guid classRoomId, Guid userId, CancellationToken ct) =>
        await db.ClassRooms.AnyAsync(r => r.Id == classRoomId &&
            r.Subject.SchoolDepartment.School.IsVerified &&
            r.Subject.SchoolDepartment.School.Status == EntityStatus.Active &&
            (r.Subject.SchoolDepartment.School.Members.Any(m => m.UserId == userId &&
                 m.Status == EntityStatus.Active && m.Role == SchoolRole.Admin) ||
             r.Lecturer.Status == EntityStatus.Active &&
             r.Lecturer.SchoolMember.UserId == userId &&
             r.Lecturer.SchoolMember.Status == EntityStatus.Active), ct);

    public static IQueryable<School> SchoolAggregate(IApplicationDbContext db) =>
        db.Schools
            .Include(s => s.Members)
            .Include(s => s.Chats).ThenInclude(c => c.Members)
            .Include(s => s.Departments).ThenInclude(d => d.Members).ThenInclude(m => m.SchoolMember)
            .Include(s => s.Departments).ThenInclude(d => d.Subjects).ThenInclude(subject => subject.Skill).ThenInclude(skill => skill.ParentSkill)
            .Include(s => s.Departments).ThenInclude(d => d.Subjects).ThenInclude(subject => subject.Prerequisites).ThenInclude(p => p.RequiredSubject)
            .Include(s => s.Departments).ThenInclude(d => d.ClassManagements).ThenInclude(c => c.DepartmentMember).ThenInclude(m => m.SchoolMember)
            .Include(s => s.Departments).ThenInclude(d => d.ClassManagements).ThenInclude(c => c.Members).ThenInclude(m => m.SchoolMember)
            .Include(s => s.Departments).ThenInclude(d => d.ClassManagements).ThenInclude(c => c.Members).ThenInclude(m => m.Transcript)
                .ThenInclude(t => t.SubTables).ThenInclude(t => t.Rows)
            .Include(s => s.Departments).ThenInclude(d => d.ClassRooms).ThenInclude(r => r.Subject).ThenInclude(subject => subject.Skill).ThenInclude(skill => skill.ParentSkill)
            .Include(s => s.Departments).ThenInclude(d => d.ClassRooms).ThenInclude(r => r.Subject).ThenInclude(subject => subject.Prerequisites).ThenInclude(p => p.RequiredSubject)
            .Include(s => s.Departments).ThenInclude(d => d.ClassRooms).ThenInclude(r => r.Lecturer).ThenInclude(m => m.SchoolMember)
            .Include(s => s.Departments).ThenInclude(d => d.ClassRooms).ThenInclude(r => r.Students)
                .ThenInclude(m => m.ClassManagementMember).ThenInclude(m => m.SchoolMember)
            .Include(s => s.Departments).ThenInclude(d => d.ClassRooms).ThenInclude(r => r.Students)
                .ThenInclude(m => m.ClassManagementMember).ThenInclude(m => m.Transcript)
                    .ThenInclude(t => t.SubTables).ThenInclude(t => t.Rows)
            .Include(s => s.Departments).ThenInclude(d => d.ClassRooms).ThenInclude(r => r.Exams)
            .Include(s => s.Departments).ThenInclude(d => d.ClassRooms).ThenInclude(r => r.Submits)
            .Include(s => s.Departments).ThenInclude(d => d.ClassRooms).ThenInclude(r => r.Projects).ThenInclude(p => p.Project)
            .AsSplitQuery();

    public static EducationDepartmentResult DepartmentResult(SchoolDepartment d) =>
        new(d.Id, d.SchoolId, d.Name, d.IsInformationTechnology,
            d.Subjects.Count, d.ClassManagements.Count, d.ClassRooms.Count);

    public static SchoolSubjectResult SubjectResult(Subject s) =>
        new(s.Id, s.DepartmentId, s.Name, s.Description, s.SkillId, s.Skill.SkillName,
            s.TargetLevel, s.IsOpen, s.Prerequisites.Select(p => p.RequiredSubjectId).ToArray());

    public static AdministrativeClassResult ClassResult(ClassManagement c) =>
        new(c.Id, c.DepartmentId, c.Name, c.AcademicYear, c.AdviserId, c.Members.Count);

    public static ClassRoomResult RoomResult(ClassRoom r) =>
        new(r.Id, r.Subject.SchoolDepartment.Id, r.SubjectId, r.Subject.Name, r.NameRoom,
            r.ProjectWeight, r.IsFinished, ToOffset(r.ProjectDueAtUtc), r.LecturerId, r.Students.Count);

    public static DateTimeOffset ToOffset(DateTime utc) =>
        new(DateTime.SpecifyKind(utc, DateTimeKind.Utc));

    public static DateTimeOffset? ToOffset(DateTime? utc) =>
        utc is null ? null : ToOffset(utc.Value);
}

public sealed class EducationReadHandlers(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<ListMySchoolsQuery, ServiceResult<IReadOnlyList<SchoolSummaryResult>>>,
    IRequestHandler<GetSchoolInformationQuery, ServiceResult<SchoolInformationResult>>,
    IRequestHandler<ListSchoolMembersQuery, ServiceResult<IReadOnlyList<SchoolMemberResult>>>,
    IRequestHandler<ListSchoolDepartmentsQuery, ServiceResult<IReadOnlyList<EducationDepartmentResult>>>,
    IRequestHandler<ListDepartmentStaffQuery, ServiceResult<IReadOnlyList<DepartmentStaffResult>>>,
    IRequestHandler<ListDepartmentSubjectsQuery, ServiceResult<IReadOnlyList<SchoolSubjectResult>>>,
    IRequestHandler<ListAdministrativeClassesQuery, ServiceResult<IReadOnlyList<AdministrativeClassResult>>>,
    IRequestHandler<ListDepartmentClassRoomsQuery, ServiceResult<IReadOnlyList<ClassRoomResult>>>,
    IRequestHandler<ListClassRoomExamsQuery, ServiceResult<IReadOnlyList<SchoolExamResult>>>,
    IRequestHandler<ListClassRoomSubmissionsQuery, ServiceResult<IReadOnlyList<SchoolSubmissionResult>>>,
    IRequestHandler<GetMyAcademicTranscriptQuery, ServiceResult<IReadOnlyList<AcademicTranscriptResult>>>,
    IRequestHandler<GetStudentAcademicTranscriptQuery, ServiceResult<IReadOnlyList<AcademicTranscriptResult>>>,
    IRequestHandler<ListClassRoomProjectsQuery, ServiceResult<IReadOnlyList<SchoolProjectResult>>>
{
    public async Task<ServiceResult<IReadOnlyList<SchoolSummaryResult>>> Handle(ListMySchoolsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<IReadOnlyList<SchoolSummaryResult>>.Unauthorized();

        var schools = await db.SchoolMembers.AsNoTracking()
            .Where(m => m.UserId == userId && m.Status == EntityStatus.Active &&
                m.School.Status == EntityStatus.Active && m.School.IsVerified)
            .Select(m => new SchoolSummaryResult(m.SchoolId, m.School.SchoolName, m.School.Field, m.Role))
            .ToListAsync(ct);
        return ServiceResult<IReadOnlyList<SchoolSummaryResult>>.Success(schools);
    }

    public async Task<ServiceResult<SchoolInformationResult>> Handle(GetSchoolInformationQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<SchoolInformationResult>.Unauthorized();
        var school = await db.Schools.AsNoTracking().SingleOrDefaultAsync(s => s.Id == query.SchoolId, ct);
        if (school is null) return ServiceResult<SchoolInformationResult>.NotFound("Không tìm thấy trường.");
        if (school.Status != EntityStatus.Active || !school.IsVerified)
            return ServiceResult<SchoolInformationResult>.NotFound("Trường chưa hoạt động.");
        if (!await EducationSupport.IsActiveSchoolMemberAsync(db, school.Id, userId, true, ct))
            return ServiceResult<SchoolInformationResult>.Forbidden("Bạn không thuộc trường này.");

        return ServiceResult<SchoolInformationResult>.Success(new(school.Id, school.SchoolName, school.Field,
            school.Email, school.Phone, school.Address.Street, school.Address.City, school.Address.Country));
    }

    public async Task<ServiceResult<IReadOnlyList<SchoolMemberResult>>> Handle(ListSchoolMembersQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<IReadOnlyList<SchoolMemberResult>>.Unauthorized();
        if (!await db.Schools.AnyAsync(s => s.Id == query.SchoolId, ct))
            return ServiceResult<IReadOnlyList<SchoolMemberResult>>.NotFound("Không tìm thấy trường.");
        if (!await EducationSupport.IsActiveSchoolAdminAsync(db, query.SchoolId, userId, ct))
            return ServiceResult<IReadOnlyList<SchoolMemberResult>>.Forbidden("Chỉ Admin trường được quản lý thành viên.");

        var members = await db.SchoolMembers.AsNoTracking()
            .Where(m => m.SchoolId == query.SchoolId && m.Status == EntityStatus.Active)
            .Include(m => m.User)
            .OrderBy(m => m.User.Profile.LastName).ThenBy(m => m.User.Profile.FirstName)
            .ToListAsync(ct);
        var result = members.Select(m => new SchoolMemberResult(
            m.Id, m.UserId, m.User.Profile.Email, m.User.Profile.FirstName,
            m.User.Profile.LastName, m.User.Profile.NickName, m.Role, m.User.Status,
            EducationSupport.ToOffset(m.CreateAt))).ToArray();
        return ServiceResult<IReadOnlyList<SchoolMemberResult>>.Success(result);
    }

    public async Task<ServiceResult<IReadOnlyList<EducationDepartmentResult>>> Handle(ListSchoolDepartmentsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<IReadOnlyList<EducationDepartmentResult>>.Unauthorized();
        if (!await db.Schools.AnyAsync(s => s.Id == query.SchoolId, ct))
            return ServiceResult<IReadOnlyList<EducationDepartmentResult>>.NotFound("Không tìm thấy trường.");
        if (!await EducationSupport.IsActiveSchoolMemberAsync(db, query.SchoolId, userId, true, ct))
            return ServiceResult<IReadOnlyList<EducationDepartmentResult>>.Forbidden("Bạn không thuộc trường này.");

        var items = await db.SchoolDepartments.AsNoTracking()
            .Where(d => d.SchoolId == query.SchoolId && d.Status == EntityStatus.Active)
            .OrderBy(d => d.Name)
            .Select(d => new EducationDepartmentResult(d.Id, d.SchoolId, d.Name, d.IsInformationTechnology,
                d.Subjects.Count, d.ClassManagements.Count, d.ClassRooms.Count))
            .ToListAsync(ct);
        return ServiceResult<IReadOnlyList<EducationDepartmentResult>>.Success(items);
    }

    public async Task<ServiceResult<IReadOnlyList<DepartmentStaffResult>>> Handle(ListDepartmentStaffQuery query, CancellationToken ct)
    {
        var schoolId = await EducationSupport.FindDepartmentSchoolIdAsync(db, query.DepartmentId, ct);
        if (schoolId is null) return ServiceResult<IReadOnlyList<DepartmentStaffResult>>.NotFound("Không tìm thấy khoa.");
        if (session.GetUserId() is not { } userId) return ServiceResult<IReadOnlyList<DepartmentStaffResult>>.Unauthorized();
        if (!await EducationSupport.IsActiveSchoolMemberAsync(db, schoolId.Value, userId, true, ct))
            return ServiceResult<IReadOnlyList<DepartmentStaffResult>>.Forbidden("Bạn không thuộc trường này.");

        var items = await db.DepartmentMembers.AsNoTracking()
            .Where(m => m.DepartmentId == query.DepartmentId && m.Status == EntityStatus.Active &&
                m.SchoolMember.Status == EntityStatus.Active)
            .OrderBy(m => m.Title)
            .Select(m => new DepartmentStaffResult(m.Id, m.SchoolMember.UserId,
                m.SchoolMember.User.Profile.Email, m.Title))
            .ToListAsync(ct);
        return ServiceResult<IReadOnlyList<DepartmentStaffResult>>.Success(items);
    }

    public async Task<ServiceResult<IReadOnlyList<SchoolSubjectResult>>> Handle(ListDepartmentSubjectsQuery query, CancellationToken ct)
    {
        var schoolId = await EducationSupport.FindDepartmentSchoolIdAsync(db, query.DepartmentId, ct);
        if (schoolId is null) return ServiceResult<IReadOnlyList<SchoolSubjectResult>>.NotFound("Không tìm thấy khoa.");
        if (session.GetUserId() is not { } userId) return ServiceResult<IReadOnlyList<SchoolSubjectResult>>.Unauthorized();
        if (!await EducationSupport.IsActiveSchoolMemberAsync(db, schoolId.Value, userId, true, ct))
            return ServiceResult<IReadOnlyList<SchoolSubjectResult>>.Forbidden("Bạn không thuộc trường này.");

        var subjects = await db.Subjects.AsNoTracking()
            .Where(s => s.DepartmentId == query.DepartmentId && s.Status == EntityStatus.Active)
            .Include(s => s.Skill)
            .Include(s => s.Prerequisites)
            .OrderBy(s => s.Name).ToListAsync(ct);
        return ServiceResult<IReadOnlyList<SchoolSubjectResult>>.Success(subjects.Select(EducationSupport.SubjectResult).ToArray());
    }

    public async Task<ServiceResult<IReadOnlyList<AdministrativeClassResult>>> Handle(ListAdministrativeClassesQuery query, CancellationToken ct)
    {
        var schoolId = await EducationSupport.FindDepartmentSchoolIdAsync(db, query.DepartmentId, ct);
        if (schoolId is null) return ServiceResult<IReadOnlyList<AdministrativeClassResult>>.NotFound("Không tìm thấy khoa.");
        if (session.GetUserId() is not { } userId) return ServiceResult<IReadOnlyList<AdministrativeClassResult>>.Unauthorized();
        if (!await EducationSupport.IsActiveSchoolMemberAsync(db, schoolId.Value, userId, true, ct))
            return ServiceResult<IReadOnlyList<AdministrativeClassResult>>.Forbidden("Bạn không thuộc trường này.");

        var classes = await db.ClassManagements.AsNoTracking()
            .Where(c => c.DepartmentId == query.DepartmentId && c.Status == EntityStatus.Active)
            .OrderBy(c => c.AcademicYear).ThenBy(c => c.Name)
            .Select(c => new AdministrativeClassResult(c.Id, c.DepartmentId, c.Name,
                c.AcademicYear, c.AdviserId, c.Members.Count(m => m.Status == EntityStatus.Active)))
            .ToListAsync(ct);
        return ServiceResult<IReadOnlyList<AdministrativeClassResult>>.Success(classes);
    }

    public async Task<ServiceResult<IReadOnlyList<ClassRoomResult>>> Handle(ListDepartmentClassRoomsQuery query, CancellationToken ct)
    {
        var schoolId = await EducationSupport.FindDepartmentSchoolIdAsync(db, query.DepartmentId, ct);
        if (schoolId is null) return ServiceResult<IReadOnlyList<ClassRoomResult>>.NotFound("Không tìm thấy khoa.");
        if (session.GetUserId() is not { } userId) return ServiceResult<IReadOnlyList<ClassRoomResult>>.Unauthorized();
        if (!await EducationSupport.IsActiveSchoolMemberAsync(db, schoolId.Value, userId, true, ct))
            return ServiceResult<IReadOnlyList<ClassRoomResult>>.Forbidden("Bạn không thuộc trường này.");

        var rooms = await db.ClassRooms.AsNoTracking()
            .Where(r => r.Subject.DepartmentId == query.DepartmentId && r.Status == EntityStatus.Active)
            .Include(r => r.Subject).Include(r => r.Lecturer).Include(r => r.Students)
            .OrderBy(r => r.NameRoom).ToListAsync(ct);
        return ServiceResult<IReadOnlyList<ClassRoomResult>>.Success(rooms.Select(EducationSupport.RoomResult).ToArray());
    }

    public async Task<ServiceResult<IReadOnlyList<SchoolExamResult>>> Handle(ListClassRoomExamsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<IReadOnlyList<SchoolExamResult>>.Unauthorized();
        if (!await db.ClassRooms.AnyAsync(r => r.Id == query.ClassRoomId, ct))
            return ServiceResult<IReadOnlyList<SchoolExamResult>>.NotFound("Không tìm thấy lớp học phần.");
        if (!await EducationSupport.CanAccessRoomAsync(db, query.ClassRoomId, userId, ct))
            return ServiceResult<IReadOnlyList<SchoolExamResult>>.Forbidden("Bạn không có quyền xem lớp học phần.");

        var exams = await db.StorageExams.AsNoTracking().Where(e => e.ClassRoomId == query.ClassRoomId)
            .OrderBy(e => e.DueAtUtc).ToListAsync(ct);
        return ServiceResult<IReadOnlyList<SchoolExamResult>>.Success(exams.Select(e =>
            new SchoolExamResult(e.Id, e.ClassRoomId, e.Name, e.Weight,
                EducationSupport.ToOffset(e.DueAtUtc))).ToArray());
    }

    public async Task<ServiceResult<IReadOnlyList<SchoolSubmissionResult>>> Handle(ListClassRoomSubmissionsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<IReadOnlyList<SchoolSubmissionResult>>.Unauthorized();
        if (!await db.StorageExams.AnyAsync(e => e.Id == query.ExamId && e.ClassRoomId == query.ClassRoomId, ct))
            return ServiceResult<IReadOnlyList<SchoolSubmissionResult>>.NotFound("Không tìm thấy bài kiểm tra.");
        if (!await EducationSupport.CanManageRoomAsync(db, query.ClassRoomId, userId, ct))
            return ServiceResult<IReadOnlyList<SchoolSubmissionResult>>.Forbidden("Chỉ giảng viên phụ trách hoặc Admin trường được xem bài nộp.");

        var submissions = await db.StorageSubmits.AsNoTracking()
            .Where(s => s.ExamId == query.ExamId)
            .Join(db.ClassManagementMembers.AsNoTracking(),
                submit => submit.ClassManagementMemberId, member => member.Id,
                (submit, member) => new
                {
                    submit.Id,
                    submit.ExamId,
                    StudentUserId = member.SchoolMember.UserId,
                    submit.StoragePath,
                    submit.SubmittedAtUtc,
                    submit.Point
                })
            .OrderBy(s => s.SubmittedAtUtc).ToListAsync(ct);
        return ServiceResult<IReadOnlyList<SchoolSubmissionResult>>.Success(submissions.Select(s =>
            new SchoolSubmissionResult(s.Id, s.ExamId, s.StudentUserId, s.StoragePath,
                EducationSupport.ToOffset(s.SubmittedAtUtc), s.Point)).ToArray());
    }

    public async Task<ServiceResult<IReadOnlyList<AcademicTranscriptResult>>> Handle(
        GetMyAcademicTranscriptQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<IReadOnlyList<AcademicTranscriptResult>>.Unauthorized();
        return await LoadTranscripts(userId, userId, ct);
    }

    public async Task<ServiceResult<IReadOnlyList<AcademicTranscriptResult>>> Handle(GetStudentAcademicTranscriptQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorId)
            return ServiceResult<IReadOnlyList<AcademicTranscriptResult>>.Unauthorized();
        if (actorId != query.StudentUserId &&
            !await db.Schools.AnyAsync(s => s.Status == EntityStatus.Active && s.IsVerified &&
                s.Members.Any(m => m.UserId == actorId && m.Status == EntityStatus.Active &&
                    (m.Role == SchoolRole.Admin ||
                     s.Departments.SelectMany(d => d.ClassManagements).Any(c =>
                         c.DepartmentMember.SchoolMember.UserId == actorId &&
                         c.Members.Any(student => student.SchoolMember.UserId == query.StudentUserId)))), ct))
            return ServiceResult<IReadOnlyList<AcademicTranscriptResult>>.Forbidden("Bạn không có quyền xem bảng điểm này.");

        return await LoadTranscripts(query.StudentUserId, actorId, ct);
    }

    public async Task<ServiceResult<IReadOnlyList<SchoolProjectResult>>> Handle(ListClassRoomProjectsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<IReadOnlyList<SchoolProjectResult>>.Unauthorized();
        if (!await db.ClassRooms.AnyAsync(r => r.Id == query.ClassRoomId, ct))
            return ServiceResult<IReadOnlyList<SchoolProjectResult>>.NotFound("Không tìm thấy lớp học phần.");
        if (!await EducationSupport.CanManageRoomAsync(db, query.ClassRoomId, userId, ct))
            return ServiceResult<IReadOnlyList<SchoolProjectResult>>.Forbidden("Chỉ giảng viên phụ trách hoặc Admin trường được xem dự án.");

        var projects = await db.SchoolProjects.AsNoTracking()
            .Where(p => p.ClassRoomId == query.ClassRoomId)
            .Join(db.ClassManagementMembers.AsNoTracking(),
                project => project.ClassManagementMemberId, member => member.Id,
                (project, member) => new
                {
                    project.Id,
                    StudentUserId = member.SchoolMember.UserId,
                    project.SubmittedAtUtc,
                    project.Point,
                    project.CreateAt
                })
            .OrderBy(p => p.CreateAt).ToListAsync(ct);
        return ServiceResult<IReadOnlyList<SchoolProjectResult>>.Success(projects.Select(p =>
            new SchoolProjectResult(p.Id, p.StudentUserId,
                EducationSupport.ToOffset(p.SubmittedAtUtc), p.Point)).ToArray());
    }

    private async Task<ServiceResult<IReadOnlyList<AcademicTranscriptResult>>> LoadTranscripts(
        Guid studentUserId, Guid actorId, CancellationToken ct)
    {
        var members = await db.ClassManagementMembers.AsNoTracking()
            .Where(m => m.SchoolMember.UserId == studentUserId &&
                m.Status == EntityStatus.Active && m.SchoolMember.Status == EntityStatus.Active)
            .Include(m => m.SchoolMember).ThenInclude(m => m.School).ThenInclude(s => s.Members)
            .Include(m => m.ClassManagement).ThenInclude(c => c.DepartmentMember).ThenInclude(m => m.SchoolMember)
            .Include(m => m.Transcript).ThenInclude(t => t.SubTables).ThenInclude(t => t.Subject)
            .Include(m => m.Transcript).ThenInclude(t => t.SubTables).ThenInclude(t => t.Rows)
            .ToListAsync(ct);
        var visible = members.Where(m =>
            m.SchoolMember.School.Status == EntityStatus.Active &&
            m.SchoolMember.School.IsVerified &&
            (actorId == studentUserId ||
             m.SchoolMember.School.Members.Any(member =>
                 member.UserId == actorId && member.Status == EntityStatus.Active &&
                 (member.Role == SchoolRole.Admin ||
                  m.ClassManagement.DepartmentMember.Status == EntityStatus.Active &&
                  m.ClassManagement.DepartmentMember.SchoolMember.Status == EntityStatus.Active &&
                  m.ClassManagement.DepartmentMember.SchoolMember.UserId == actorId))))
            .ToList();
        var roomIds = visible.SelectMany(m => m.Transcript.SubTables).Select(t => t.ClassRoomId).Distinct().ToArray();
        var roomNames = await db.ClassRooms.AsNoTracking().Where(r => roomIds.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, r => r.NameRoom, ct);

        var results = visible.Select(member => new AcademicTranscriptResult(studentUserId,
            member.Transcript.SubTables.OrderBy(table => table.Subject.Name).Select(table =>
            {
                roomNames.TryGetValue(table.ClassRoomId, out var roomName);
                return new TranscriptRowResult(table.SubjectId, table.Subject.Name, table.ClassRoomId,
                    roomName ?? string.Empty, table.Point, table.Rating, table.IsPassed, table.IsSkillApplied,
                    table.Rows.Select(row => new TranscriptAssessmentResult(
                        row.Name, row.Point, row.Weight, row.RatingExam)).ToArray());
            }).ToArray(), member.Transcript.Average)).ToArray();
        return ServiceResult<IReadOnlyList<AcademicTranscriptResult>>.Success(results);
    }
}

public sealed class EducationManagementHandlers(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<CreateSchoolDepartmentCommand, ServiceResult<EducationDepartmentResult>>,
    IRequestHandler<AddSchoolMemberCommand, ServiceResult>,
    IRequestHandler<RemoveSchoolMemberCommand, ServiceResult>,
    IRequestHandler<AddDepartmentStaffCommand, ServiceResult>,
    IRequestHandler<CreateSchoolSubjectCommand, ServiceResult<SchoolSubjectResult>>,
    IRequestHandler<SetSchoolSubjectOpenCommand, ServiceResult>,
    IRequestHandler<AddSubjectPrerequisiteCommand, ServiceResult>,
    IRequestHandler<RemoveSubjectPrerequisiteCommand, ServiceResult>,
    IRequestHandler<CreateAdministrativeClassCommand, ServiceResult<AdministrativeClassResult>>,
    IRequestHandler<AddAdministrativeClassStudentCommand, ServiceResult>,
    IRequestHandler<ChangeAdministrativeClassAdviserCommand, ServiceResult>,
    IRequestHandler<CreateClassRoomCommand, ServiceResult<ClassRoomResult>>,
    IRequestHandler<EnrollClassRoomStudentCommand, ServiceResult>,
    IRequestHandler<ChangeClassRoomLecturerCommand, ServiceResult>
{
    public async Task<ServiceResult<EducationDepartmentResult>> Handle(CreateSchoolDepartmentCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<EducationDepartmentResult>.Unauthorized();
        var school = await EducationSupport.SchoolAggregate(db).SingleOrDefaultAsync(s => s.Id == command.SchoolId, ct);
        if (school is null) return ServiceResult<EducationDepartmentResult>.NotFound("Không tìm thấy trường.");
        return await Save(EducationSupport.Map(
            school.CreateDepartment(userId, command.Request.Name, command.Request.IsInformationTechnology),
            EducationSupport.DepartmentResult), ct);
    }

    public async Task<ServiceResult> Handle(AddSchoolMemberCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var school = await EducationSupport.SchoolAggregate(db).SingleOrDefaultAsync(s => s.Id == command.SchoolId, ct);
        if (school is null) return ServiceResult.NotFound("Không tìm thấy trường.");
        if (school.Status != EntityStatus.Active || !school.IsVerified ||
            !school.Members.Any(m => m.UserId == userId && m.Status == EntityStatus.Active &&
                m.Role == SchoolRole.Admin))
            return ServiceResult.Forbidden("Chỉ Admin trường được quản lý thành viên.");
        if (command.Request.UserId == Guid.Empty || command.Request.Role == SchoolRole.None ||
            !Enum.IsDefined(command.Request.Role))
            return ServiceResult.Failure("Thành viên hoặc vai trò không hợp lệ.");
        if (!await db.Users.AnyAsync(u => u.Id == command.Request.UserId && u.Status == EntityStatus.Active, ct))
            return ServiceResult.NotFound("Không tìm thấy tài khoản đang hoạt động.");
        var result = school.AddMember(userId, command.Request.UserId, command.Request.Role);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(RemoveSchoolMemberCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var school = await EducationSupport.SchoolAggregate(db).SingleOrDefaultAsync(s => s.Id == command.SchoolId, ct);
        if (school is null) return ServiceResult.NotFound("Không tìm thấy trường.");
        var result = school.RemoveMember(userId, command.UserId);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(AddDepartmentStaffCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var schoolId = await EducationSupport.FindDepartmentSchoolIdAsync(db, command.DepartmentId, ct);
        if (schoolId is null) return ServiceResult.NotFound("Không tìm thấy khoa.");
        var school = await EducationSupport.SchoolAggregate(db).SingleAsync(s => s.Id == schoolId, ct);
        if (!await db.Users.AnyAsync(u => u.Id == command.Request.UserId && u.Status == EntityStatus.Active, ct))
            return ServiceResult.NotFound("Không tìm thấy tài khoản đang hoạt động.");
        var result = school.AddDepartmentMember(userId, command.DepartmentId,
            command.Request.UserId, command.Request.Title);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult<SchoolSubjectResult>> Handle(CreateSchoolSubjectCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<SchoolSubjectResult>.Unauthorized();
        var schoolId = await EducationSupport.FindDepartmentSchoolIdAsync(db, command.DepartmentId, ct);
        if (schoolId is null) return ServiceResult<SchoolSubjectResult>.NotFound("Không tìm thấy khoa.");
        var school = await EducationSupport.SchoolAggregate(db).SingleAsync(s => s.Id == schoolId, ct);
        var skill = await db.Skills.SingleOrDefaultAsync(s => s.Id == command.Request.SkillId, ct);
        if (skill is null) return ServiceResult<SchoolSubjectResult>.NotFound("Không tìm thấy kỹ năng.");
        var created = school.CreateSubject(userId, command.DepartmentId, command.Request.Name,
            command.Request.Description, skill, command.Request.TargetLevel);
        return await Save(EducationSupport.Map(created, EducationSupport.SubjectResult), ct);
    }

    public async Task<ServiceResult> Handle(SetSchoolSubjectOpenCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var school = await LoadDepartmentSchool(command.DepartmentId, ct);
        if (school is null) return ServiceResult.NotFound("Không tìm thấy khoa.");
        var result = school.SetSubjectOpen(userId, command.DepartmentId, command.SubjectId, command.IsOpen);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(AddSubjectPrerequisiteCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var school = await LoadDepartmentSchool(command.DepartmentId, ct);
        if (school is null) return ServiceResult.NotFound("Không tìm thấy khoa.");
        var result = school.AddPrerequisite(userId, command.DepartmentId, command.SubjectId, command.RequiredSubjectId);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(RemoveSubjectPrerequisiteCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var school = await LoadDepartmentSchool(command.DepartmentId, ct);
        if (school is null) return ServiceResult.NotFound("Không tìm thấy khoa.");
        var result = school.RemovePrerequisite(userId, command.DepartmentId, command.SubjectId, command.RequiredSubjectId);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult<AdministrativeClassResult>> Handle(CreateAdministrativeClassCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<AdministrativeClassResult>.Unauthorized();
        var school = await LoadDepartmentSchool(command.DepartmentId, ct);
        if (school is null) return ServiceResult<AdministrativeClassResult>.NotFound("Không tìm thấy khoa.");
        var request = command.Request;
        return await Save(EducationSupport.Map(
            school.CreateClassManagement(userId, command.DepartmentId, request.Name,
                request.AcademicYear, request.AdviserDepartmentMemberId),
            EducationSupport.ClassResult), ct);
    }

    public async Task<ServiceResult> Handle(AddAdministrativeClassStudentCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var school = await LoadDepartmentSchool(command.DepartmentId, ct);
        if (school is null) return ServiceResult.NotFound("Không tìm thấy khoa.");
        var result = school.AddStudent(userId, command.DepartmentId, command.ClassId, command.StudentUserId);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return EducationSupport.WithoutData(result);
    }

    public async Task<ServiceResult> Handle(ChangeAdministrativeClassAdviserCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var school = await LoadDepartmentSchool(command.DepartmentId, ct);
        if (school is null) return ServiceResult.NotFound("Không tìm thấy khoa.");
        var result = school.ChangeAdviser(userId, command.DepartmentId, command.ClassId, command.DepartmentMemberId);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult<ClassRoomResult>> Handle(CreateClassRoomCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<ClassRoomResult>.Unauthorized();
        var school = await LoadDepartmentSchool(command.DepartmentId, ct);
        if (school is null) return ServiceResult<ClassRoomResult>.NotFound("Không tìm thấy khoa.");
        var request = command.Request;
        var result = school.OpenClassRoom(userId, command.DepartmentId, request.SubjectId,
            request.Name, request.LecturerDepartmentMemberId, request.ProjectWeight);
        return await Save(EducationSupport.Map(result, EducationSupport.RoomResult), ct);
    }

    public async Task<ServiceResult> Handle(EnrollClassRoomStudentCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var school = await LoadDepartmentSchool(command.DepartmentId, ct);
        if (school is null) return ServiceResult.NotFound("Không tìm thấy khoa.");
        var result = school.EnrollStudent(userId, command.DepartmentId, command.ClassRoomId, command.StudentUserId);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult> Handle(ChangeClassRoomLecturerCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var school = await LoadDepartmentSchool(command.DepartmentId, ct);
        if (school is null) return ServiceResult.NotFound("Không tìm thấy khoa.");
        var result = school.ChangeLecturer(userId, command.DepartmentId,
            command.ClassRoomId, command.DepartmentMemberId);
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    private async Task<School?> LoadDepartmentSchool(Guid departmentId, CancellationToken ct)
    {
        var schoolId = await EducationSupport.FindDepartmentSchoolIdAsync(db, departmentId, ct);
        return schoolId is { } id
            ? await EducationSupport.SchoolAggregate(db).SingleOrDefaultAsync(s => s.Id == id, ct)
            : null;
    }

    private async Task<ServiceResult<T>> Save<T>(ServiceResult<T> result, CancellationToken ct)
    {
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }

    private async Task<ServiceResult> Save(ServiceResult result, CancellationToken ct)
    {
        if (result.IsSuccess) await db.SaveChangesAsync(ct);
        return result;
    }
}
