using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

[Index(nameof(CourseId), nameof(IsOpen))]
public sealed class SchoolProjectTopic : AggregateRoot
{
    public Guid SchoolId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(SchoolId))]
    public School School { get; private set; } = null!;
    public Guid CourseId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(CourseId))]
    public Course Course { get; private set; } = null!;
    public Guid TeacherId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(TeacherId))]
    public Teacher Teacher { get; private set; } = null!;
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public int MaxTeamSize { get; private set; }
    public DateOnly DueDate { get; private set; }
    public bool IsOpen { get; private set; } = true;

    private readonly List<SchoolProjectTeam> _teams = new();
    public IReadOnlyCollection<SchoolProjectTeam> Teams => _teams.AsReadOnly();

    private SchoolProjectTopic() { }

    private SchoolProjectTopic(
        Guid schoolId,
        Guid courseId,
        Guid teacherId,
        string title,
        string description,
        int maxTeamSize,
        DateOnly dueDate)
    {
        SchoolId = schoolId;
        CourseId = courseId;
        TeacherId = teacherId;
        Title = title.Trim();
        Description = description.Trim();
        MaxTeamSize = maxTeamSize;
        DueDate = dueDate;
    }

    public static Result<SchoolProjectTopic> Create(
        Course course,
        Teacher teacher,
        string title,
        string description,
        int maxTeamSize,
        DateOnly dueDate)
    {
        if (course is null || course.Id == Guid.Empty || course.Status != EntityStatus.Active)
            return Result<SchoolProjectTopic>.Failure("Môn học không hợp lệ hoặc đã ngừng hoạt động.");
        if (teacher is null || !teacher.IsActive || teacher.Id != course.TeacherId ||
            teacher.SchoolId != course.SchoolId)
            return Result<SchoolProjectTopic>.Failure("Giảng viên phải là giảng viên phụ trách môn học.");
        if (string.IsNullOrWhiteSpace(title) || title.Length > 200 ||
            string.IsNullOrWhiteSpace(description) || description.Length > 4000)
            return Result<SchoolProjectTopic>.Failure("Tên và mô tả đề tài là bắt buộc và không vượt giới hạn.");
        if (maxTeamSize < 1 || maxTeamSize > 100)
            return Result<SchoolProjectTopic>.Failure("Số thành viên tối đa phải từ 1 đến 100.");
        if (dueDate < DateOnly.FromDateTime(DateTime.UtcNow))
            return Result<SchoolProjectTopic>.Failure("Hạn trình bày không được ở trong quá khứ.");
        return Result<SchoolProjectTopic>.Success(new SchoolProjectTopic(
            course.SchoolId, course.Id, teacher.Id, title, description, maxTeamSize, dueDate));
    }

    public Result SetOpen(bool isOpen)
    {
        if (isOpen && DueDate < DateOnly.FromDateTime(DateTime.UtcNow))
            return Result.Failure("Không thể mở lại đề tài đã quá hạn.");
        IsOpen = isOpen;
        return Result.Success();
    }

    public Result<SchoolProjectTeam> SubmitTeam(
        Guid leaderStudentId,
        string leaderCode,
        string leaderName,
        IReadOnlyCollection<Guid> memberStudentIds)
    {
        if (!IsOpen || DueDate < DateOnly.FromDateTime(DateTime.UtcNow))
            return Result<SchoolProjectTeam>.Failure("Đề tài hiện không nhận đăng ký nhóm.");
        if (leaderStudentId == Guid.Empty || string.IsNullOrWhiteSpace(leaderCode) ||
            string.IsNullOrWhiteSpace(leaderName))
            return Result<SchoolProjectTeam>.Failure("Thông tin trưởng nhóm không hợp lệ.");
        if (memberStudentIds.Count is < 1 || memberStudentIds.Count > MaxTeamSize ||
            memberStudentIds.Any(id => id == Guid.Empty) ||
            memberStudentIds.Distinct().Count() != memberStudentIds.Count ||
            !memberStudentIds.Contains(leaderStudentId))
            return Result<SchoolProjectTeam>.Failure("Danh sách thành viên nhóm không hợp lệ.");
        if (_teams.Any(team =>
                team.Status != ProjectTopicTeamStatus.Rejected &&
                team.Members.Any(member => memberStudentIds.Contains(member.StudentId))))
            return Result<SchoolProjectTeam>.Failure("Một hoặc nhiều thành viên đã thuộc nhóm đang hoạt động.");

        var team = SchoolProjectTeam.Create(
            Id, leaderStudentId, leaderCode.Trim(), leaderName.Trim(), memberStudentIds);
        _teams.Add(team);
        return Result<SchoolProjectTeam>.Success(team);
    }

    public Result ReviewTeam(Guid teamId, ProjectTopicTeamStatus status, string? note)
    {
        if (status is not (ProjectTopicTeamStatus.Approved or ProjectTopicTeamStatus.Rejected))
            return Result.Failure("Trạng thái duyệt nhóm không hợp lệ.");
        var team = _teams.SingleOrDefault(item => item.Id == teamId);
        if (team is null) return Result.Failure("Không tìm thấy nhóm trong đề tài.");
        if (status == ProjectTopicTeamStatus.Approved && HasApprovedMemberOverlap(teamId))
            return Result.Failure("Không thể duyệt: thành viên đã thuộc nhóm khác được duyệt.");
        return team.Review(status, note);
    }

    public bool HasApprovedMemberOverlap(Guid teamId)
    {
        var team = _teams.SingleOrDefault(item => item.Id == teamId);
        return team is not null &&
               _teams.Where(item => item.Id != teamId && item.Status == ProjectTopicTeamStatus.Approved)
                   .SelectMany(item => item.Members)
                   .Any(member => team.Members.Any(candidate => candidate.StudentId == member.StudentId));
    }
}

public sealed class SchoolProjectTeam
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid TopicId { get; private set; }
    public Guid LeaderStudentId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(LeaderStudentId))]
    public Student LeaderStudent { get; private set; } = null!;
    public string LeaderCode { get; private set; } = string.Empty;
    public string LeaderName { get; private set; } = string.Empty;
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public ProjectTopicTeamStatus Status { get; private set; }
    public string ReviewNote { get; private set; } = string.Empty;

    private readonly List<SchoolProjectTeamMember> _members = new();
    public IReadOnlyCollection<SchoolProjectTeamMember> Members => _members.AsReadOnly();

    private SchoolProjectTeam() { }

    private SchoolProjectTeam(
        Guid topicId,
        Guid leaderStudentId,
        string leaderCode,
        string leaderName,
        IReadOnlyCollection<Guid> memberStudentIds)
    {
        TopicId = topicId;
        LeaderStudentId = leaderStudentId;
        LeaderCode = leaderCode;
        LeaderName = leaderName;
        SubmittedAtUtc = DateTimeOffset.UtcNow;
        Status = ProjectTopicTeamStatus.Pending;
        _members.AddRange(memberStudentIds.Select(id =>
            SchoolProjectTeamMember.Create(id, id == leaderStudentId)));
    }

    internal static SchoolProjectTeam Create(
        Guid topicId,
        Guid leaderStudentId,
        string leaderCode,
        string leaderName,
        IReadOnlyCollection<Guid> memberStudentIds) =>
        new(topicId, leaderStudentId, leaderCode, leaderName, memberStudentIds);

    internal Result Review(ProjectTopicTeamStatus status, string? note)
    {
        if (Status != ProjectTopicTeamStatus.Pending)
            return Result.Failure("Chỉ có thể duyệt nhóm đang chờ xử lý.");
        if (status == ProjectTopicTeamStatus.Rejected && string.IsNullOrWhiteSpace(note))
            return Result.Failure("Cần ghi lý do từ chối nhóm.");
        Status = status;
        ReviewNote = note?.Trim() ?? string.Empty;
        return Result.Success();
    }
}

public sealed class SchoolProjectTeamMember
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid StudentId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(StudentId))]
    public Student Student { get; private set; } = null!;
    public bool IsLeader { get; private set; }

    private SchoolProjectTeamMember() { }

    private SchoolProjectTeamMember(Guid studentId, bool isLeader)
    {
        StudentId = studentId;
        IsLeader = isLeader;
    }

    internal static SchoolProjectTeamMember Create(Guid studentId, bool isLeader) =>
        new(studentId, isLeader);
}
