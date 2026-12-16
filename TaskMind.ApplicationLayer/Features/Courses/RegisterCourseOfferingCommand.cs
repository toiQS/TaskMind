using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Courses;

/// <summary>Registers the active student in a course offering.</summary>
public sealed record RegisterCourseOfferingCommand(Guid OfferingId)
    : IRequest<ServiceResult>;

public sealed partial class CourseOfferingHandlers : IRequestHandler<RegisterCourseOfferingCommand, ServiceResult>
{
    /// <summary>Checks student and school eligibility, then enrolls the active student.</summary>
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
}
