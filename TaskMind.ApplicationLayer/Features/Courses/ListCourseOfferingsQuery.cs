using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Courses;

public sealed record ListCourseOfferingsQuery(Guid SchoolId)
    : IRequest<ServiceResult<CourseOfferingListDto>>;

public sealed partial class CourseOfferingHandlers : IRequestHandler<ListCourseOfferingsQuery, ServiceResult<CourseOfferingListDto>>
{
    public async Task<ServiceResult<CourseOfferingListDto>> Handle(
        ListCourseOfferingsQuery query,
        CancellationToken ct)
    {
        var school = await _db.Schools.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == query.SchoolId &&
                    item.IsVerified &&
                    item.Status == EntityStatus.Active,
            ct);
        if (school is null)
            return ServiceResult<CourseOfferingListDto>.NotFound("Không tìm thấy cơ sở đào tạo đang hoạt động.");

        var offerings = await _db.CourseOfferings.AsNoTracking()
            .Include(item => item.Enrollments)
            .Where(item => item.SchoolId == query.SchoolId)
            .OrderBy(item => item.ScheduleDays)
            .ThenBy(item => item.StartTime)
            .ToListAsync(ct);
        var courseIds = offerings.Select(item => item.CourseId).Distinct().ToArray();
        var courseNames = await _db.Courses.AsNoTracking()
            .Where(item => courseIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, ct);
        return ServiceResult<CourseOfferingListDto>.Success(new CourseOfferingListDto(
            offerings.Select(item => ToDto(item, courseNames[item.CourseId])).ToArray()));
    }
}
