using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Projects;

/// <summary>Represents a command to review a school project team.</summary>
public sealed record ReviewSchoolProjectTeamCommand(
    Guid TopicId,
    Guid TeamId,
    ReviewSchoolProjectTeamRequest Request)
    : IRequest<ServiceResult>;

/// <summary>Handles school project topic workflows.</summary>
public sealed partial class SchoolProjectTopicHandlers : IRequestHandler<ReviewSchoolProjectTeamCommand, ServiceResult>
{
    /// <summary>Processes the request to review a school project team.</summary>
    public async Task<ServiceResult> Handle(
        ReviewSchoolProjectTeamCommand command,
        CancellationToken ct)
    {
        if (!Enum.TryParse<ProjectTopicTeamStatus>(command.Request.Status, true, out var status) ||
            (status != ProjectTopicTeamStatus.Approved && status != ProjectTopicTeamStatus.Rejected))
            return ServiceResult.Failure("Trạng thái duyệt nhóm không hợp lệ.");
        var topic = await _db.SchoolProjectTopics.Include(item => item.Teams)
            .ThenInclude(item => item.Members)
            .SingleOrDefaultAsync(item => item.Id == command.TopicId, ct);
        if (topic is null) return ServiceResult.NotFound("Không tìm thấy đề tài.");
        var actor = await CurrentAccount(ct);
        if (actor is not Teacher teacher || !teacher.IsActive || teacher.Id != topic.TeacherId)
            return ServiceResult.Forbidden();
        if (!await _db.Schools.AnyAsync(item =>
                item.Id == topic.SchoolId &&
                item.IsVerified && item.Status == EntityStatus.Active, ct))
            return ServiceResult.Forbidden();
        if (status == ProjectTopicTeamStatus.Approved && topic.HasApprovedMemberOverlap(command.TeamId))
            return ServiceResult.Failure("Không thể duyệt: thành viên đã thuộc nhóm khác được duyệt.");
        var result = topic.ReviewTeam(command.TeamId, status, command.Request.Note);
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(status == ProjectTopicTeamStatus.Approved
            ? "Đã duyệt nhóm."
            : "Đã yêu cầu nhóm chỉnh sửa.");
    }
}
