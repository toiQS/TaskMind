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
    public async Task<ServiceResult> Handle(AssignReflectionTestPaperCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorId) return ServiceResult.Unauthorized();
        var request = await db.SkillReflectionRequests.SingleOrDefaultAsync(item => item.Id == command.RequestId, ct);
        if (request is null) return ServiceResult.NotFound("Không tìm thấy yêu cầu đánh giá kỹ năng.");
        var company = await LoadCompany(request.CompanyId, ct);
        if (company is null) return ServiceResult.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserReviewStaffSkill(actorId, request.StaffUserId))
            return ServiceResult.Forbidden("Bạn không có quyền giao bài đánh giá.");

        var paper = await db.TestPapers.SingleOrDefaultAsync(item => item.Id == command.TestPaperId, ct);
        if (paper is null) return ServiceResult.NotFound("Không tìm thấy đề đánh giá.");
        var assigned = request.AssignAssessment(paper);
        if (!assigned.IsSuccess) return assigned;
        await db.SaveChangesAsync(ct);
        return assigned;
    }
}
