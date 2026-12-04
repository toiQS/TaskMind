using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Projects;

public sealed record GetCourseQuery(Guid CourseId) : IRequest<ServiceResult<CourseDto>>;

public sealed partial class CourseManagementHandlers : IRequestHandler<GetCourseQuery, ServiceResult<CourseDto>>
{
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
