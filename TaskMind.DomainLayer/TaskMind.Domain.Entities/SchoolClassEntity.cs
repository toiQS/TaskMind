using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

[Index(nameof(SchoolId), nameof(Name))]
public sealed class SchoolClassEntity : AggregateRoot
{
    public Guid SchoolId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(SchoolId))]
    public School School { get; private set; } = null!;
    public Guid? TeacherId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(TeacherId))]
    public Teacher? Teacher { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string ScheduleDays { get; private set; } = string.Empty;
    public string ScheduleTime { get; private set; } = string.Empty;
    public string ScheduleLocation { get; private set; } = string.Empty;

    private readonly List<SchoolClassMember> _members = new();
    public IReadOnlyCollection<SchoolClassMember> Members => _members.AsReadOnly();

    private SchoolClassEntity() { }

    private SchoolClassEntity(Guid schoolId, string name, string description, Guid? teacherId)
    {
        SchoolId = schoolId;
        SetName(name);
        Description = description.Trim();
        TeacherId = teacherId;
    }

    public static Result<SchoolClassEntity> Create(Guid schoolId, string name, string? description, Guid? teacherId)
    {
        if (schoolId == Guid.Empty)
            return Result<SchoolClassEntity>.Failure("SchoolId không hợp lệ.");
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
            return Result<SchoolClassEntity>.Failure("Tên lớp không hợp lệ.");
        if (description?.Length > 2000)
            return Result<SchoolClassEntity>.Failure("Mô tả lớp không được vượt quá 2000 ký tự.");
        return Result<SchoolClassEntity>.Success(new SchoolClassEntity(schoolId, name.Trim(), description ?? string.Empty, teacherId));
    }

    public Result Update(string name, string? description, Guid? teacherId)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
            return Result.Failure("Tên lớp không hợp lệ.");
        SetName(name.Trim());
        Description = description?.Trim() ?? string.Empty;
        TeacherId = teacherId;
        return Result.Success();
    }

    public Result SetSchedule(string days, string time, string location)
    {
        if (string.IsNullOrWhiteSpace(days) || days.Length > 100)
            return Result.Failure("Lịch học không hợp lệ.");
        ScheduleDays = days.Trim();
        ScheduleTime = time?.Trim() ?? string.Empty;
        ScheduleLocation = location?.Trim() ?? string.Empty;
        return Result.Success();
    }

    public Result AddStudent(Guid studentId)
    {
        if (studentId == Guid.Empty)
            return Result.Failure("StudentId không hợp lệ.");
        if (_members.Any(member => member.StudentId == studentId))
            return Result.Failure("Học viên đã có trong lớp.");
        _members.Add(new SchoolClassMember(studentId));
        return Result.Success();
    }

    public Result RemoveStudent(Guid studentId)
    {
        var member = _members.SingleOrDefault(item => item.StudentId == studentId);
        if (member is null)
            return Result.Failure("Không tìm thấy học viên trong lớp.");
        _members.Remove(member);
        return Result.Success();
    }
}

public sealed class SchoolClassMember
{
    [Key]
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid SchoolClassEntityId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(SchoolClassEntityId))]
    public SchoolClassEntity SchoolClass { get; private set; } = null!;
    public Guid StudentId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(StudentId))]
    public Student Student { get; private set; } = null!;

    private SchoolClassMember() { }

    internal SchoolClassMember(Guid studentId)
    {
        StudentId = studentId;
    }
}
