using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Skills;

public sealed partial class SkillLevelUpRequestHandler
{
    public async Task<ServiceResult<Guid>> Handle(CreateSkillLevelUpRequestCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<Guid>.Unauthorized();
        if (session.GetWorkspace()?.Kind != WorkspaceKind.Personal)
            return ServiceResult<Guid>.Forbidden("Chỉ người dùng mới được yêu cầu xét cấp độ kỹ năng.");

        var user = await db.Users.Include(item => item.Skills)
            .SingleOrDefaultAsync(item => item.Id == userId, ct);
        if (user is null || user.Status != EntityStatus.Active)
            return ServiceResult<Guid>.Forbidden("Tài khoản người dùng không hoạt động.");
        var skill = await db.Skills.SingleOrDefaultAsync(item =>
            item.Id == command.Request.SkillId && item.IsApproved && item.Status == EntityStatus.Active, ct);
        if (skill is null) return ServiceResult<Guid>.NotFound("Không tìm thấy kỹ năng đã được duyệt.");
        if (skill.ParentSkillId is not null)
            return ServiceResult<Guid>.Failure("Yêu cầu cấp độ chỉ áp dụng cho kỹ năng chính.");

        var currentLevel = user.Skills.SingleOrDefault(item => item.SkillId == skill.Id)?.Level;
        if (await db.SkillLevelUpRequests.AnyAsync(item =>
                item.UserId == userId && item.SkillId == skill.Id &&
                item.Progress == SkillLevelRequestStatus.Pending, ct))
            return ServiceResult<Guid>.Conflict("Đã có yêu cầu đang chờ xét cho kỹ năng này.");

        var created = SkillLevelUpRequest.Create(
            userId, skill.Id, currentLevel, command.Request.Evidence, command.Request.AssessmentSubmissionId);
        if (!created.IsSuccess || created.Data is null)
            return created.IsConflict
                ? ServiceResult<Guid>.Conflict(created.Message)
                : ServiceResult<Guid>.Failure(created.Message);

        if (command.Request.AssessmentSubmissionId is { } submissionId)
        {
            var attempt = await db.TestAttempts.Include(item => item.TestPaper)
                .SingleOrDefaultAsync(item => item.Id == submissionId && item.UserId == userId, ct);
            if (attempt is null || attempt.Progress != AttemptStatus.Graded || attempt.IsPassed != true ||
                attempt.TestPaper.SkillId != skill.Id ||
                attempt.TestPaper.Level != created.Data.RequestedLevel)
                return ServiceResult<Guid>.Failure("Bài đánh giá không đạt hoặc không phù hợp với kỹ năng và cấp yêu cầu.");
        }

        db.SkillLevelUpRequests.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(created.Data.Id, "Đã gửi yêu cầu xét cấp độ kỹ năng.");
    }
}
