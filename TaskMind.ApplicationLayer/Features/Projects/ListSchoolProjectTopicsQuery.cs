using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a query to list school project topics.</summary>
public sealed record ListSchoolProjectTopicsQuery(Guid SchoolId)
    : IRequest<ServiceResult<SchoolProjectTopicListDto>>;

/// <summary>Handles school project topic workflows.</summary>
public sealed partial class SchoolProjectTopicHandlers : IRequestHandler<ListSchoolProjectTopicsQuery, ServiceResult<SchoolProjectTopicListDto>>
{
    /// <summary>Retrieves data for the query to list school project topics.</summary>
    public async Task<ServiceResult<SchoolProjectTopicListDto>> Handle(
        ListSchoolProjectTopicsQuery query,
        CancellationToken ct)
    {
        var school = await _db.Schools.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == query.SchoolId &&
                    item.IsVerified && item.Status == EntityStatus.Active,
            ct);
        if (school is null)
            return ServiceResult<SchoolProjectTopicListDto>.NotFound("Không tìm thấy cơ sở đào tạo.");
        var actor = await CurrentAccount(ct);
        if (!await CanViewSchoolTopics(actor, query.SchoolId, ct))
            return ServiceResult<SchoolProjectTopicListDto>.Forbidden();

        var topics = await _db.SchoolProjectTopics.AsNoTracking()
            .Include(item => item.Teams)
            .ThenInclude(item => item.Members)
            .Where(item => item.SchoolId == query.SchoolId)
            .OrderBy(item => item.DueDate)
            .ToListAsync(ct);
        var studentIds = topics.SelectMany(item => item.Teams)
            .SelectMany(item => item.Members).Select(item => item.StudentId).Distinct().ToArray();
        var students = await _db.Students.AsNoTracking().Include(item => item.Profile)
            .Where(item => studentIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, ct);
        var currentStudentId = actor is Student currentStudent ? currentStudent.Id : (Guid?)null;
        return ServiceResult<SchoolProjectTopicListDto>.Success(new SchoolProjectTopicListDto(
            topics.Select(item => ToDto(item, students, currentStudentId)).ToArray()));
    }
}
