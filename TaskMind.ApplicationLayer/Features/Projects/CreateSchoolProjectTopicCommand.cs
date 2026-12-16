using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to create a school project topic.</summary>
public sealed record CreateSchoolProjectTopicCommand(Guid SchoolId, CreateSchoolProjectTopicRequest Request)
    : IRequest<ServiceResult<Guid>>;

/// <summary>Handles school project topic workflows.</summary>
public sealed partial class SchoolProjectTopicHandlers : IRequestHandler<CreateSchoolProjectTopicCommand, ServiceResult<Guid>>
{
    /// <summary>Processes the request to create a school project topic.</summary>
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
}
