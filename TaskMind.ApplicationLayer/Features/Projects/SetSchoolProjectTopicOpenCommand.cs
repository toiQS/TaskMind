using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to set whether a school project topic is open.</summary>
public sealed record SetSchoolProjectTopicOpenCommand(Guid TopicId, bool IsOpen)
    : IRequest<ServiceResult>;

/// <summary>Handles school project topic workflows.</summary>
public sealed partial class SchoolProjectTopicHandlers : IRequestHandler<SetSchoolProjectTopicOpenCommand, ServiceResult>
{
    /// <summary>Processes the request to set school project topic open.</summary>
    public async Task<ServiceResult> Handle(SetSchoolProjectTopicOpenCommand command, CancellationToken ct)
    {
        var topic = await _db.SchoolProjectTopics.SingleOrDefaultAsync(
            item => item.Id == command.TopicId, ct);
        if (topic is null) return ServiceResult.NotFound("Không tìm thấy đề tài.");
        var actor = await CurrentAccount(ct);
        if (actor is not Teacher teacher || !teacher.IsActive || teacher.Id != topic.TeacherId)
            return ServiceResult.Forbidden();
        if (!await _db.Schools.AnyAsync(item =>
                item.Id == topic.SchoolId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult.Forbidden();
        var result = topic.SetOpen(command.IsOpen);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(command.IsOpen ? "Đã mở nhận nhóm." : "Đã đóng nhận nhóm.");
    }
}
