using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record SchoolProjectTeamMemberDto(Guid StudentId, string Name, bool IsLeader);
public sealed record SchoolProjectTeamDto(
    Guid Id,
    Guid LeaderStudentId,
    string LeaderCode,
    string LeaderName,
    DateTimeOffset SubmittedAtUtc,
    string Status,
    string ReviewNote,
    IReadOnlyCollection<SchoolProjectTeamMemberDto> Members);
public sealed record SchoolProjectTopicDto(
    Guid Id,
    Guid CourseId,
    Guid TeacherId,
    string Title,
    string Description,
    int MaxTeamSize,
    DateOnly DueDate,
    bool IsOpen,
    IReadOnlyCollection<SchoolProjectTeamDto> Teams);
public sealed record SchoolProjectTopicListDto(IReadOnlyCollection<SchoolProjectTopicDto> Items);
public sealed record CreateSchoolProjectTopicRequest(
    Guid CourseId,
    string Title,
    string Description,
    int MaxTeamSize,
    DateOnly DueDate);
public sealed record SubmitSchoolProjectTeamRequest(IReadOnlyCollection<Guid> MemberStudentIds);
public sealed record ReviewSchoolProjectTeamRequest(string Status, string? Note);
public sealed record SetSchoolProjectTopicOpenRequest(bool IsOpen);

public sealed record ListSchoolProjectTopicsQuery(Guid SchoolId)
    : IRequest<ServiceResult<SchoolProjectTopicListDto>>;
public sealed record CreateSchoolProjectTopicCommand(Guid SchoolId, CreateSchoolProjectTopicRequest Request)
    : IRequest<ServiceResult<Guid>>;
public sealed record SetSchoolProjectTopicOpenCommand(Guid TopicId, bool IsOpen)
    : IRequest<ServiceResult>;
public sealed record SubmitSchoolProjectTeamCommand(Guid TopicId, SubmitSchoolProjectTeamRequest Request)
    : IRequest<ServiceResult<Guid>>;
public sealed record ReviewSchoolProjectTeamCommand(
    Guid TopicId,
    Guid TeamId,
    ReviewSchoolProjectTeamRequest Request)
    : IRequest<ServiceResult>;

public sealed class SchoolProjectTopicHandlers :
    IRequestHandler<ListSchoolProjectTopicsQuery, ServiceResult<SchoolProjectTopicListDto>>,
    IRequestHandler<CreateSchoolProjectTopicCommand, ServiceResult<Guid>>,
    IRequestHandler<SetSchoolProjectTopicOpenCommand, ServiceResult>,
    IRequestHandler<SubmitSchoolProjectTeamCommand, ServiceResult<Guid>>,
    IRequestHandler<ReviewSchoolProjectTeamCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public SchoolProjectTopicHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult<SchoolProjectTopicListDto>> Handle(
        ListSchoolProjectTopicsQuery query,
        CancellationToken ct)
    {
        var school = await _db.Schools.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == query.SchoolId &&
                    item.IsVerified && item.Status == EntityStatus.Active,
            ct);
        if (school is null)
            return ServiceResult<SchoolProjectTopicListDto>.NotFound("Không tìm thấy cơ sở đào tạo.");
        var actor = await CurrentAccount(ct);
        if (!await CanViewSchoolTopics(actor, query.SchoolId, ct))
            return ServiceResult<SchoolProjectTopicListDto>.Forbidden();

        var topics = await _db.SchoolProjectTopics.AsNoTracking()
            .Include(item => item.Teams)
            .ThenInclude(item => item.Members)
            .Where(item => item.SchoolId == query.SchoolId)
            .OrderBy(item => item.DueDate)
            .ToListAsync(ct);
        var studentIds = topics.SelectMany(item => item.Teams)
            .SelectMany(item => item.Members).Select(item => item.StudentId).Distinct().ToArray();
        var students = await _db.Students.AsNoTracking().Include(item => item.Profile)
            .Where(item => studentIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, ct);
        var currentStudentId = actor is Student currentStudent ? currentStudent.Id : (Guid?)null;
        return ServiceResult<SchoolProjectTopicListDto>.Success(new SchoolProjectTopicListDto(
            topics.Select(item => ToDto(item, students, currentStudentId)).ToArray()));
    }

    public async Task<ServiceResult<Guid>> Handle(
        CreateSchoolProjectTopicCommand command,
        CancellationToken ct)
    {
        var actor = await CurrentAccount(ct);
        if (actor is not Teacher teacher || !teacher.IsActive ||
            teacher.SchoolId != command.SchoolId)
            return ServiceResult<Guid>.Forbidden();
        var schoolIsActive = await _db.Schools.AnyAsync(item =>
            item.Id == command.SchoolId && item.IsVerified && item.Status == EntityStatus.Active, ct);
        if (!schoolIsActive)
            return ServiceResult<Guid>.NotFound("Không tìm thấy cơ sở đào tạo đang hoạt động.");
        var course = await _db.Courses.Include(item => item.Students).SingleOrDefaultAsync(
            item => item.Id == command.Request.CourseId &&
                    item.SchoolId == command.SchoolId &&
                    item.TeacherId == teacher.Id,
            ct);
        if (course is null) return ServiceResult<Guid>.Forbidden("Môn học không thuộc giảng viên hiện tại.");
        if (command.Request.MaxTeamSize > course.Students.Count)
            return ServiceResult<Guid>.Failure("Giới hạn nhóm không thể vượt quá sĩ số môn học.");

        var result = SchoolProjectTopic.Create(
            course,
            teacher,
            command.Request.Title,
            command.Request.Description,
            command.Request.MaxTeamSize,
            command.Request.DueDate);
        if (!result.IsSuccess || result.Data is null)
            return ServiceResult<Guid>.Failure(result.Message);
        _db.SchoolProjectTopics.Add(result.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(result.Data.Id, "Đã tạo đề tài cho môn học.");
    }

    public async Task<ServiceResult> Handle(SetSchoolProjectTopicOpenCommand command, CancellationToken ct)
    {
        var topic = await _db.SchoolProjectTopics.SingleOrDefaultAsync(
            item => item.Id == command.TopicId, ct);
        if (topic is null) return ServiceResult.NotFound("Không tìm thấy đề tài.");
        var actor = await CurrentAccount(ct);
        if (actor is not Teacher teacher || !teacher.IsActive || teacher.Id != topic.TeacherId)
            return ServiceResult.Forbidden();
        if (!await _db.Schools.AnyAsync(item =>
                item.Id == topic.SchoolId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult.Forbidden();
        var result = topic.SetOpen(command.IsOpen);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(command.IsOpen ? "Đã mở nhận nhóm." : "Đã đóng nhận nhóm.");
    }

    public async Task<ServiceResult<Guid>> Handle(
        SubmitSchoolProjectTeamCommand command,
        CancellationToken ct)
    {
        var topic = await _db.SchoolProjectTopics
            .Include(item => item.Teams)
            .ThenInclude(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.TopicId, ct);
        if (topic is null) return ServiceResult<Guid>.NotFound("Không tìm thấy đề tài.");
        var actor = await CurrentAccount(ct);
        if (actor is not Student leader || !leader.IsActive || leader.SchoolId != topic.SchoolId)
            return ServiceResult<Guid>.Forbidden("Chỉ học viên thuộc lớp đào tạo mới được lập nhóm.");
        if (!await _db.Schools.AnyAsync(item =>
                item.Id == topic.SchoolId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult<Guid>.Forbidden();

        var memberIds = command.Request.MemberStudentIds?.Distinct().ToArray() ?? Array.Empty<Guid>();
        if (memberIds.Length != command.Request.MemberStudentIds?.Count)
            return ServiceResult<Guid>.Failure("Danh sách thành viên bị trùng.");
        var members = await _db.Students.AsNoTracking()
            .Where(item => memberIds.Contains(item.Id) &&
                           item.SchoolId == topic.SchoolId &&
                           item.IsActive &&
                           item.IsVerified &&
                           item.Status == EntityStatus.Active)
            .ToListAsync(ct);
        if (members.Count != memberIds.Length)
            return ServiceResult<Guid>.Failure("Mọi thành viên phải là học viên đang hoạt động của cơ sở.");
        var course = await _db.Courses.Include(item => item.Students)
            .SingleOrDefaultAsync(item => item.Id == topic.CourseId, ct);
        if (course is null || members.Any(student =>
                !course.Students.Any(enrollment => enrollment.StudentId == student.Id)))
            return ServiceResult<Guid>.Failure("Mọi thành viên phải ghi danh vào môn học của đề tài.");
        if (topic.Teams.Where(item => item.Status != ProjectTopicTeamStatus.Rejected)
            .SelectMany(item => item.Members)
            .Any(member => memberIds.Contains(member.StudentId)))
            return ServiceResult<Guid>.Failure("Một hoặc nhiều thành viên đã thuộc nhóm đang hoạt động cho đề tài.");

        var result = topic.SubmitTeam(
            leader.Id,
            leader.Id.ToString("N")[..8],
            $"{leader.Profile.FirstName} {leader.Profile.LastName}".Trim(),
            memberIds);
        if (!result.IsSuccess || result.Data is null)
            return ServiceResult<Guid>.Failure(result.Message);
        _db.Entry(result.Data).State = EntityState.Added;
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(result.Data.Id, "Đã gửi nhóm cho giảng viên duyệt.");
    }

    public async Task<ServiceResult> Handle(
        ReviewSchoolProjectTeamCommand command,
        CancellationToken ct)
    {
        if (!Enum.TryParse<ProjectTopicTeamStatus>(command.Request.Status, true, out var status) ||
            (status != ProjectTopicTeamStatus.Approved && status != ProjectTopicTeamStatus.Rejected))
            return ServiceResult.Failure("Trạng thái duyệt nhóm không hợp lệ.");
        var topic = await _db.SchoolProjectTopics.Include(item => item.Teams)
            .ThenInclude(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.TopicId, ct);
        if (topic is null) return ServiceResult.NotFound("Không tìm thấy đề tài.");
        var actor = await CurrentAccount(ct);
        if (actor is not Teacher teacher || !teacher.IsActive || teacher.Id != topic.TeacherId)
            return ServiceResult.Forbidden();
        if (!await _db.Schools.AnyAsync(item =>
                item.Id == topic.SchoolId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult.Forbidden();
        if (status == ProjectTopicTeamStatus.Approved && topic.HasApprovedMemberOverlap(command.TeamId))
            return ServiceResult.Failure("Không thể duyệt: thành viên đã thuộc nhóm khác được duyệt.");
        var result = topic.ReviewTeam(command.TeamId, status, command.Request.Note);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(status == ProjectTopicTeamStatus.Approved
            ? "Đã duyệt nhóm."
            : "Đã yêu cầu nhóm chỉnh sửa.");
    }

    private async Task<Account?> CurrentAccount(CancellationToken ct)
    {
        var id = _session.GetUserId();
        if (!id.HasValue || id.Value == Guid.Empty) return null;
        var account = await _db.Accounts.SingleOrDefaultAsync(item => item.Id == id.Value, ct);
        if (account is Student)
            account = await _db.Students.Include(item => item.Profile)
                .SingleOrDefaultAsync(item => item.Id == id.Value, ct);
        else if (account is Teacher)
            account = await _db.Teachers.Include(item => item.Profile)
                .SingleOrDefaultAsync(item => item.Id == id.Value, ct);
        return account is { IsVerified: true, Status: EntityStatus.Active } ? account : null;
    }

    private async Task<bool> CanViewSchoolTopics(Account? actor, Guid schoolId, CancellationToken ct)
    {
        if (actor is Student student && student.IsActive && student.SchoolId == schoolId)
            return true;
        if (actor is Teacher teacher && teacher.IsActive && teacher.SchoolId == schoolId)
            return true;
        return actor is AdminSchool admin && admin.SchoolId == schoolId &&
               await _db.Schools.AnyAsync(item =>
                   item.Id == schoolId && item.IsVerified && item.Status == EntityStatus.Active, ct);
    }

    private static SchoolProjectTopicDto ToDto(
        SchoolProjectTopic topic,
        IReadOnlyDictionary<Guid, Student> students,
        Guid? currentStudentId) => new(
        topic.Id,
        topic.CourseId,
        topic.TeacherId,
        topic.Title,
        topic.Description,
        topic.MaxTeamSize,
        topic.DueDate,
        topic.IsOpen,
        topic.Teams
            .Where(item => !currentStudentId.HasValue ||
                           item.Members.Any(member => member.StudentId == currentStudentId.Value))
            .OrderBy(item => item.SubmittedAtUtc)
            .Select(team => new SchoolProjectTeamDto(
                team.Id,
                team.LeaderStudentId,
                team.LeaderCode,
                team.LeaderName,
                team.SubmittedAtUtc,
                team.Status.ToString(),
                team.ReviewNote,
                team.Members.Select(member => new SchoolProjectTeamMemberDto(
                    member.StudentId,
                    students.TryGetValue(member.StudentId, out var student)
                        ? $"{student.Profile.FirstName} {student.Profile.LastName}".Trim()
                        : string.Empty,
                    member.IsLeader)).ToArray())).ToArray());
}
