using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Courses;

/// <summary>Opens or closes registration for a school course offering.</summary>
public sealed record SetCourseOfferingRegistrationCommand(
    Guid SchoolId,
    Guid OfferingId,
    bool IsOpen)
    : IRequest<ServiceResult>;

public sealed partial class CourseOfferingHandlers : IRequestHandler<SetCourseOfferingRegistrationCommand, ServiceResult>
{
    /// <summary>Verifies school management access and changes the offering's registration state.</summary>
    public async Task<ServiceResult> Handle(
        SetCourseOfferingRegistrationCommand command,
        CancellationToken ct)
    {
        var offering = await _db.CourseOfferings.Include(item => item.Enrollments)
            .SingleOrDefaultAsync(
                item => item.Id == command.OfferingId && item.SchoolId == command.SchoolId,
                ct);
        if (offering is null) return ServiceResult.NotFound("Không tìm thấy lớp học.");
        if (!await CanManageSchool(offering.SchoolId, ct)) return ServiceResult.Forbidden();
        var result = offering.SetRegistrationOpen(command.IsOpen);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(command.IsOpen ? "Đã mở đăng ký lớp học." : "Đã đóng đăng ký lớp học.");
    }
}
