using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to create a course.</summary>
public sealed record CreateCourseCommand(Guid SchoolId, string Name, Guid TeacherId)
    : IRequest<ServiceResult<Guid>>;

/// <summary>Handles course management workflows.</summary>
public sealed partial class CourseManagementHandlers : IRequestHandler<CreateCourseCommand, ServiceResult<Guid>>
{
    /// <summary>Processes the request to create a course.</summary>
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
}
