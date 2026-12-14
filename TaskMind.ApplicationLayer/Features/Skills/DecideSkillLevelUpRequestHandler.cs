using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Handles the workflow to approve or reject a skill level-up request.</summary>
public sealed class DecideSkillLevelUpRequestHandler :
    IRequestHandler<DecideSkillLevelUpRequestCommand, ServiceResult>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;

    public DecideSkillLevelUpRequestHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to approve or reject a skill level-up request.</summary>
    public async Task<ServiceResult> Handle(DecideSkillLevelUpRequestCommand command, CancellationToken ct)
    {
        var actor = await SkillWorkflowRules.GetActiveAccount(_db, _session, ct);
        if (actor is null) return ServiceResult.Forbidden("Không xác định được tài khoản đang hoạt động.");
        var request = await _db.SkillLevelUpRequests.SingleOrDefaultAsync(item => item.Id == command.RequestId, ct);
        if (request is null) return ServiceResult.NotFound("Không tìm thấy yêu cầu nâng kỹ năng.");
        var result = command.Approve
            ? request.Approve(actor.Id)
            : request.Reject(actor.Id, command.Reason ?? string.Empty);
        if (!result.IsSuccess) return ServiceResult.Forbidden(result.Message);

        if (command.Approve)
        {
            var profile = await _db.SkillProfiles.Include(item => item.Records)
                .ThenInclude(record => record.Endorsements)
                .SingleOrDefaultAsync(item => item.UserId == request.UserId, ct);
            if (profile is null) return ServiceResult.NotFound("Không tìm thấy hồ sơ kỹ năng.");
            var applied = profile.ApplyLevelUp(request);
            if (!applied.IsSuccess) return ServiceResult.Failure(applied.Message);
            var history = SkillHistoryEntry.Record(
                request.UserId, request.SkillId, SkillChangeSource.UserInitiated, actor.Id,
                SkillHistoryOutcome.Applied, request.CurrentLevel,
                request.CurrentLevel.Next(), relatedRequestId: request.Id);
            if (!history.IsSuccess || history.Data is null)
                return ServiceResult.Failure(history.Message);
            _db.SkillHistoryEntries.Add(history.Data);
        }
        else
        {
            var history = SkillHistoryEntry.Record(
                request.UserId, request.SkillId, SkillChangeSource.UserInitiated, actor.Id,
                SkillHistoryOutcome.Rejected, request.CurrentLevel,
                relatedRequestId: request.Id, rejectionReason: request.RejectionReason);
            if (!history.IsSuccess || history.Data is null)
                return ServiceResult.Failure(history.Message);
            _db.SkillHistoryEntries.Add(history.Data);
        }
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(command.Approve ? "Đã duyệt và áp dụng yêu cầu nâng kỹ năng." : "Đã từ chối yêu cầu nâng kỹ năng.");
    }
}
