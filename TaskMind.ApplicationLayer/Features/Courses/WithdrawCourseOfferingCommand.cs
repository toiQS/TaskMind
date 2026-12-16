using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;

namespace TaskMind.ApplicationLayer.Features.Courses;

/// <summary>Withdraws the active student from a course offering.</summary>
public sealed record WithdrawCourseOfferingCommand(Guid OfferingId)
    : IRequest<ServiceResult>;

public sealed partial class CourseOfferingHandlers : IRequestHandler<WithdrawCourseOfferingCommand, ServiceResult>
{
    /// <summary>Removes the active student's enrollment in the specified offering.</summary>
    public async Task<ServiceResult> Handle(WithdrawCourseOfferingCommand command, CancellationToken ct)
    {
        var offering = await _db.CourseOfferings.Include(item => item.Enrollments)
            .SingleOrDefaultAsync(item => item.Id == command.OfferingId, ct);
        if (offering is null) return ServiceResult.NotFound("Không tìm thấy lớp học.");
        var account = await GetActiveAccount(ct);
        if (account is not Student student)
            return ServiceResult.Forbidden("Chỉ học viên đang hoạt động được rút đăng ký lớp.");
        if (!offering.Enrollments.Any(item => item.StudentId == student.Id))
            return ServiceResult.NotFound("Học viên chưa đăng ký lớp học này.");
        var result = offering.Withdraw(student.Id);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã rút đăng ký lớp học.");
    }
}
