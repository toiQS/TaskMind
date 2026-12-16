using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a query to list courses.</summary>
public sealed record ListCoursesQuery(Guid SchoolId, int Page, int PageSize)
    : IRequest<ServiceResult<CoursePageDto>>;

/// <summary>Handles course management workflows.</summary>
public sealed partial class CourseManagementHandlers : IRequestHandler<ListCoursesQuery, ServiceResult<CoursePageDto>>
{
    /// <summary>Retrieves data for the query to list courses.</summary>
    public async Task<ServiceResult<CoursePageDto>> Handle(
        ListCoursesQuery query, CancellationToken ct)
    {
        if (query.Page < 1 || query.PageSize is < 1 or > 100)
            return ServiceResult<CoursePageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        var school = await _db.Schools.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == query.SchoolId, ct);
        if (school is null)
            return ServiceResult<CoursePageDto>.NotFound("Không tìm thấy cơ sở đào tạo.");

        var courses = _db.Courses.AsNoTracking()
            .Include(item => item.Students)
            .Where(item => item.SchoolId == query.SchoolId);
        var total = await courses.CountAsync(ct);
        var rows = await courses.OrderBy(item => item.Name).ThenBy(item => item.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .ToArrayAsync(ct);
        return ServiceResult<CoursePageDto>.Success(
            new CoursePageDto(rows.Select(ToDto).ToArray(), query.Page, query.PageSize, total));
    }
}
