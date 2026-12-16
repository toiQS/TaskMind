using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Handles the workflow to associate related skills with a skill.</summary>
public sealed class LinkRelatedSkillsHandler :
    IRequestHandler<LinkRelatedSkillsCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public LinkRelatedSkillsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to associate related skills with a skill.</summary>
    public async Task<ServiceResult> Handle(LinkRelatedSkillsCommand command, CancellationToken ct)
    {
        if (await SkillWorkflowRules.GetSystemAdmin(_db, _session, ct) is null)
            return ServiceResult.Forbidden("Chỉ Admin hệ thống mới có quyền liên kết kỹ năng.");
        if (command.SkillIds is null || command.SkillIds.Count == 0 ||
            command.SkillIds.Any(id => id == Guid.Empty) ||
            command.SkillIds.Distinct().Count() != command.SkillIds.Count ||
            command.SkillIds.Contains(command.SkillId))
            return ServiceResult.Failure("Danh sách kỹ năng liên quan không hợp lệ.");
        var skills = await _db.Skills.Where(item =>
            item.IsApproved && item.Status == EntityStatus.Active &&
            (item.Id == command.SkillId || command.SkillIds.Contains(item.Id))).ToListAsync(ct);
        if (skills.Count != command.SkillIds.Count + 1)
            return ServiceResult.NotFound("Không tìm thấy kỹ năng nguồn hoặc một/một số kỹ năng liên quan đã duyệt.");
        var source = skills.Single(item => item.Id == command.SkillId);
        foreach (var id in command.SkillIds)
        {
            var result = source.LinkRelatedSkill(id);
            if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        }
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã liên kết các kỹ năng liên quan.");
    }
}
