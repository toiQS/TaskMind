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

public sealed partial class SchoolProjectTopicHandlers
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public SchoolProjectTopicHandlers(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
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
