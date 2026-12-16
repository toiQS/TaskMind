using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Handles the workflow to create a skill level-up request.</summary>
public sealed class CreateSkillLevelUpRequestHandler :
    IRequestHandler<CreateSkillLevelUpRequestCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public CreateSkillLevelUpRequestHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to create a skill level-up request.</summary>
    public async Task<ServiceResult<Guid>> Handle(CreateSkillLevelUpRequestCommand command, CancellationToken ct)
    {
        if (!Enum.TryParse<SkillLevelUpMethod>(command.Request.RequestType?.Trim(), true, out var type) ||
            !Enum.IsDefined(type) ||
            !string.Equals(Enum.GetName(type), command.Request.RequestType?.Trim(), StringComparison.OrdinalIgnoreCase))
            return ServiceResult<Guid>.Failure("Hình thức nâng cấp không hợp lệ.");
        var accountResult = await SkillAccountResolver.ResolveAsync(_db, _session, ct);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult<Guid>.Forbidden(accountResult.Message);
        var skill = await _db.Skills.AnyAsync(item =>
            item.Id == command.Request.SkillId && item.IsApproved && item.Status == EntityStatus.Active, ct);
        if (!skill) return ServiceResult<Guid>.NotFound("Không tìm thấy kỹ năng đã được duyệt.");

        var approverId = type == SkillLevelUpMethod.Endorsement
            ? command.Request.ApproverAccountId.GetValueOrDefault()
            : Guid.Empty;
        if (type == SkillLevelUpMethod.Endorsement)
        {
            var approver = await _db.Accounts.SingleOrDefaultAsync(item =>
                item.Id == approverId && item.IsVerified && item.Status == EntityStatus.Active, ct);
            if (approver is null || approver.Id == accountResult.Data.AccountId ||
                !await SkillWorkflowRules.CanEndorse(
                    _db, approver, accountResult.Data.AccountId, accountResult.Data.UserId, ct))
                return ServiceResult<Guid>.Failure("Người bảo lãnh không hợp lệ hoặc không đủ thẩm quyền.");
        }

        var profile = await _db.SkillProfiles.Include(item => item.Records)
            .ThenInclude(record => record.Endorsements)
            .SingleOrDefaultAsync(item => item.UserId == accountResult.Data.UserId, ct);
        if (profile is null) return ServiceResult<Guid>.NotFound("Bạn chưa có hồ sơ kỹ năng.");
        var requested = profile.RequestLevelUp(command.Request.SkillId, approverId, type);
        if (!requested.IsSuccess || requested.Data is null)
            return ServiceResult<Guid>.Failure(requested.Message);
        _db.SkillLevelUpRequests.Add(requested.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(requested.Data.Id, "Đã gửi yêu cầu nâng cấp kỹ năng.");
    }
}
