using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Skills.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

public sealed class DecideSkillProposalHandler :
    IRequestHandler<DecideSkillProposalCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public DecideSkillProposalHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    public async Task<ServiceResult> Handle(DecideSkillProposalCommand command, CancellationToken ct)
    {
        if (await SkillWorkflowRules.GetSystemAdmin(_db, _session, ct) is null)
            return ServiceResult.Forbidden("Chỉ Admin hệ thống mới có quyền duyệt đề xuất.");
        var skill = await _db.Skills.SingleOrDefaultAsync(item => item.Id == command.SkillId, ct);
        if (skill is null) return ServiceResult.NotFound("Không tìm thấy đề xuất kỹ năng.");
        var result = command.Approve ? skill.Approve() : skill.Reject();
        if (!result.IsSuccess) return ServiceResult.Failure(result.Message);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(command.Approve ? "Đã duyệt kỹ năng." : "Đã từ chối đề xuất kỹ năng.");
    }
}
