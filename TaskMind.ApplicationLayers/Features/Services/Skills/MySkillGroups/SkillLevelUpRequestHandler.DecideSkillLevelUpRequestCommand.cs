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
    public async Task<ServiceResult> Handle(DecideSkillLevelUpRequestCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } adminId)
            return ServiceResult.Unauthorized();
        if (session.GetWorkspace()?.Kind != WorkspaceKind.Admin)
            return ServiceResult.Forbidden("Chỉ quản trị viên được xét yêu cầu cấp độ kỹ năng.");
        var admin = await db.Admins.SingleOrDefaultAsync(item =>
            item.Id == adminId && item.Status == EntityStatus.Active, ct);
        if (admin is null)
            return ServiceResult.Forbidden("Tài khoản quản trị không hoạt động.");

        var request = await db.SkillLevelUpRequests.SingleOrDefaultAsync(item => item.Id == command.RequestId, ct);
        if (request is null) return ServiceResult.NotFound("Không tìm thấy yêu cầu xét cấp độ.");
        if (command.Approve)
        {
            var user = await db.Users.Include(item => item.Skills)
                .SingleOrDefaultAsync(item => item.Id == request.UserId, ct);
            var skill = await db.Skills.SingleOrDefaultAsync(item => item.Id == request.SkillId, ct);
            if (user is null || user.Status != EntityStatus.Active ||
                skill is null || skill.Status != EntityStatus.Active || !skill.IsApproved)
                return ServiceResult.Conflict("Tài khoản hoặc kỹ năng không còn khả dụng.");
            if (skill.ParentSkillId is not null)
                return ServiceResult.Conflict("Yêu cầu cấp độ chỉ áp dụng cho kỹ năng chính.");

            if (request.AssessmentSubmissionId is { } submissionId)
            {
                var attempt = await db.TestAttempts.Include(item => item.TestPaper)
                    .SingleOrDefaultAsync(item => item.Id == submissionId && item.UserId == request.UserId, ct);
                if (attempt is null || attempt.Progress != AttemptStatus.Graded || attempt.IsPassed != true ||
                    attempt.TestPaper.SkillId != request.SkillId ||
                    attempt.TestPaper.Level != request.RequestedLevel)
                    return ServiceResult.Conflict("Minh chứng đánh giá không còn hợp lệ.");
            }

            var currentLevel = user.Skills.SingleOrDefault(item => item.SkillId == request.SkillId)?.Level;
            if (currentLevel is null)
            {
                if (request.CurrentLevel is not null || request.RequestedLevel != SkillLevel.Beginner)
                    return ServiceResult.Conflict("Cấp độ kỹ năng đã thay đổi kể từ khi gửi yêu cầu.");
                var added = user.AddSkill(skill, request.RequestedLevel);
                if (!added.IsSuccess) return added;
            }
            else if (currentLevel is { } current && current.GetRank() < request.RequestedLevel.GetRank())
            {
                if (request.CurrentLevel != current ||
                    current.Next() != request.RequestedLevel)
                    return ServiceResult.Conflict("Cấp độ kỹ năng đã thay đổi kể từ khi gửi yêu cầu.");
                var upgraded = admin.UpgradeUserSkill(user, request.SkillId);
                if (!upgraded.IsSuccess) return upgraded;
            }
        }

        var decision = admin.DecideSkillLevelUpRequest(request, command.Approve, command.Reason);
        if (!decision.IsSuccess) return decision;
        await db.SaveChangesAsync(ct);
        return decision;
    }
}
