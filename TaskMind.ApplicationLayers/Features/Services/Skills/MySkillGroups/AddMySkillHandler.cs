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

public sealed class AddMySkillHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    : IRequestHandler<AddMySkillCommand, ServiceResult<SkillResult>>
{
    public async Task<ServiceResult<SkillResult>> Handle(AddMySkillCommand command, CancellationToken ct)
    {
        // Tự khai chỉ được Beginner; cấp cao hơn phải qua bài thi.
        if (!string.IsNullOrWhiteSpace(command.Level) &&
            !command.Level.Trim().Equals(nameof(SkillLevel.Beginner), StringComparison.OrdinalIgnoreCase))
            return ServiceResult<SkillResult>.Failure("Chỉ tự thêm được cấp Beginner. Hãy làm bài thi để lên cấp.");

        var userId = session.GetUserId();
        var user = await db.Users.Include(u => u.Skills).SingleOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return ServiceResult<SkillResult>.Forbidden("Chỉ tài khoản người dùng có kỹ năng.");
        var skill = await db.Skills.SingleOrDefaultAsync(s => s.Id == command.SkillId, ct);
        if (skill is null) return ServiceResult<SkillResult>.NotFound("Không tìm thấy kỹ năng.");

        var added = user.AddSkill(skill);
        if (added.IsConflict) return ServiceResult<SkillResult>.Conflict(added.Message);
        if (!added.IsSuccess) return ServiceResult<SkillResult>.Failure(added.Message);

        await db.SaveChangesAsync(ct);
        return ServiceResult<SkillResult>.Success(new SkillResult(skill.Id, skill.SkillName,
            nameof(SkillLevel.Beginner), skill.Category.ToString()), added.Message);
    }
}
