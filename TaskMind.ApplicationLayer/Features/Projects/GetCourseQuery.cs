using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a query that retrieves a course.</summary>
public sealed record GetCourseQuery(Guid CourseId) : IRequest<ServiceResult<CourseDto>>;

/// <summary>Handles course management workflows.</summary>
public sealed partial class CourseManagementHandlers : IRequestHandler<GetCourseQuery, ServiceResult<CourseDto>>
{
    /// <summary>Retrieves data for the query to retrieve course.</summary>
    public async Task<ServiceResult<CourseDto>> Handle(
        GetCourseQuery query, CancellationToken ct)
    {
        var course = await _db.Courses.AsNoTracking()
            .Include(item => item.Students)
            .SingleOrDefaultAsync(item => item.Id == query.CourseId, ct);
        return course is null
            ? ServiceResult<CourseDto>.NotFound("Không tìm thấy khoá học.")
            : ServiceResult<CourseDto>.Success(ToDto(course));
    }
}
