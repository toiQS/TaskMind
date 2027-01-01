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
    public async Task<ServiceResult> Handle(LinkSkillAssessmentSubmissionCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var request = await db.SkillLevelUpRequests.SingleOrDefaultAsync(
            item => item.Id == command.RequestId && item.UserId == userId, ct);
        if (request is null) return ServiceResult.NotFound("Không tìm thấy yêu cầu xét cấp độ.");

        var attempt = await db.TestAttempts.Include(item => item.TestPaper)
            .SingleOrDefaultAsync(item => item.Id == command.SubmissionId && item.UserId == userId, ct);
        if (attempt is null || attempt.Progress != AttemptStatus.Graded || attempt.IsPassed != true ||
            attempt.TestPaper.SkillId != request.SkillId ||
            attempt.TestPaper.Level != request.RequestedLevel)
            return ServiceResult.Failure("Bài đánh giá không đạt hoặc không phù hợp với kỹ năng và cấp yêu cầu.");

        var result = request.LinkAssessmentSubmission(command.SubmissionId);
        if (!result.IsSuccess) return result;
        await db.SaveChangesAsync(ct);
        return result;
    }
}
