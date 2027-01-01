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
    public async Task<ServiceResult<Guid>> Handle(
        CreateSkillReflectionRequestCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } actorId) return ServiceResult<Guid>.Unauthorized();
        var company = await LoadCompany(command.CompanyId, ct);
        if (company is null) return ServiceResult<Guid>.NotFound("Không tìm thấy công ty.");
        if (!company.CanUserReviewStaffSkill(actorId, command.StaffId))
            return ServiceResult<Guid>.Forbidden("Bạn không có quyền yêu cầu đánh giá kỹ năng của nhân viên này.");

        var staff = await db.Users.Include(item => item.Skills)
            .SingleOrDefaultAsync(item => item.Id == command.StaffId && item.Status == EntityStatus.Active, ct);
        if (staff is null || staff.Skills.All(item => item.SkillId != command.Request.SkillId))
            return ServiceResult<Guid>.NotFound("Nhân viên chưa có kỹ năng được yêu cầu đánh giá.");
        var skill = await db.Skills.SingleOrDefaultAsync(item =>
            item.Id == command.Request.SkillId && item.IsApproved && item.Status == EntityStatus.Active, ct);
        if (skill is null) return ServiceResult<Guid>.NotFound("Không tìm thấy kỹ năng đã được duyệt.");
        if (await db.SkillReflectionRequests.AnyAsync(item =>
                item.CompanyId == command.CompanyId && item.StaffUserId == command.StaffId &&
                item.SkillId == command.Request.SkillId && item.Progress == SkillReflectionStatus.Pending, ct))
            return ServiceResult<Guid>.Conflict("Đã có yêu cầu đánh giá đang chờ xử lý.");

        var created = SkillReflectionRequest.Create(
            command.CompanyId, command.StaffId, command.Request.SkillId, actorId,
            command.Request.Evidence, command.Request.Message);
        if (!created.IsSuccess || created.Data is null)
            return created.IsConflict
                ? ServiceResult<Guid>.Conflict(created.Message)
                : ServiceResult<Guid>.Failure(created.Message);

        db.SkillReflectionRequests.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(created.Data.Id, "Đã tạo yêu cầu đánh giá kỹ năng.");
    }
}
