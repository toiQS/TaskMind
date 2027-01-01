using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Skills;

public sealed partial class SkillReflectionHandlers
{
    public async Task<ServiceResult> Handle(ReviewSkillReflectionRequestCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorId) return ServiceResult.Unauthorized();
        var request = await db.SkillReflectionRequests.SingleOrDefaultAsync(item => item.Id == command.RequestId, ct);
        if (request is null) return ServiceResult.NotFound("Không tìm thấy yêu cầu đánh giá kỹ năng.");
        var company = await LoadCompany(request.CompanyId, ct);
        if (company is null) return ServiceResult.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserReviewStaffSkill(actorId, request.StaffUserId))
            return ServiceResult.Forbidden("Bạn không có quyền xét yêu cầu đánh giá này.");

        if (command.Approve && request.AssessmentTestPaperId is { } paperId)
        {
            var passed = await db.TestAttempts.AnyAsync(item =>
                item.UserId == request.StaffUserId && item.TestPaperId == paperId &&
                item.Progress == AttemptStatus.Graded && item.IsPassed == true, ct);
            if (!passed)
                return ServiceResult.Conflict("Nhân viên chưa đạt bài đánh giá được giao.");
        }

        var result = request.Decide(command.Approve, command.Reason);
        if (!result.IsSuccess) return result;
        await db.SaveChangesAsync(ct);
        return result;
    }
}
