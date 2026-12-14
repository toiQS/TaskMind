using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to submit school project team.</summary>
public sealed record SubmitSchoolProjectTeamCommand(Guid TopicId, SubmitSchoolProjectTeamRequest Request)
    : IRequest<ServiceResult<Guid>>;

/// <summary>Handles school project topic workflows.</summary>
public sealed partial class SchoolProjectTopicHandlers : IRequestHandler<SubmitSchoolProjectTeamCommand, ServiceResult<Guid>>
{
    /// <summary>Processes the request to submit school project team.</summary>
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
}
