using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Organizations;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed partial class AccountAccessAppealHandlers
{
    public async Task<ServiceResult> Handle(
        DecideAccountAccessAppealCommand command, CancellationToken ct)
    {
        var admin = await OrganizationRules.GetSystemAdmin(_db, _session, ct);
        if (admin is null)
            return ServiceResult.Forbidden();
        if (!Enum.TryParse<AccountAccessAppealStatus>(command.Request.Decision, true, out var decision) ||
            decision is not (AccountAccessAppealStatus.Accepted or AccountAccessAppealStatus.Rejected))
            return ServiceResult.Failure("Quyết định chỉ nhận Accepted hoặc Rejected.");

        var appeal = await _db.AccountAccessAppeals
            .SingleOrDefaultAsync(item => item.Id == command.AppealId, ct);
        if (appeal is null)
            return ServiceResult.NotFound("Không tìm thấy kháng nghị.");
        var account = await _db.Accounts.SingleOrDefaultAsync(
            item => item.Id == appeal.AccountId, ct);
        if (account is null)
            return ServiceResult.Error("Không tìm thấy tài khoản liên kết với kháng nghị.");

        var decidedAtUtc = DateTimeOffset.UtcNow;
        var result = appeal.Decide(admin, account, decision, command.Request.Reason, decidedAtUtc);
        if (!result.IsSuccess)
            return ServiceResult.Failure(result.Message);

        var audit = AuditLog.Record(
            admin.Id,
            decision == AccountAccessAppealStatus.Accepted
                ? "AccountAccessAppealAccepted"
                : "AccountAccessAppealRejected",
            nameof(AccountAccessAppeal),
            appeal.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult.Error(audit.Message);

        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult.Success(
            decision == AccountAccessAppealStatus.Accepted
                ? "Đã chấp nhận kháng nghị và khôi phục quyền truy cập."
                : "Đã từ chối kháng nghị; trạng thái tài khoản được giữ nguyên.");
    }
}
