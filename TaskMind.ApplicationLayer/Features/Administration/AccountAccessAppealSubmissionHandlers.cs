using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Administration;

public sealed partial class AccountAccessAppealHandlers
{
    public async Task<ServiceResult<AccountAccessAppealResponse>> Handle(
        SubmitAccountAccessAppealCommand command, CancellationToken ct)
    {
        var accountId = _session.GetUserId();
        if (accountId is null || accountId == Guid.Empty)
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized();

        var account = await _db.Accounts
            .SingleOrDefaultAsync(item => item.Id == accountId, ct);
        if (account is null)
            return ServiceResult<AccountAccessAppealResponse>.NotFound("Không tìm thấy tài khoản.");
        return await SubmitAppeal(account, command.Request.Reason, ct);
    }

    public async Task<ServiceResult<AccountAccessAppealResponse>> Handle(
        SubmitRestrictedAccountAccessAppealCommand command, CancellationToken ct)
    {
        const string invalidCredentials =
            "Thông tin xác thực không hợp lệ hoặc tài khoản không đủ điều kiện gửi kháng nghị.";
        if (!AuthRules.IsValidEmail(command.Request.Email) ||
            string.IsNullOrWhiteSpace(command.Request.Password))
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized(invalidCredentials);

        var candidates = await AccountEmailQueries.FindByEmailAsync(
            _db, command.Request.Email, ct);
        var matching = candidates.Where(account =>
            AuthRules.PasswordMatches(command.Request.Password, account.Security.PasswordHash))
            .ToArray();
        if (matching.Length != 1 ||
            matching[0] is not { IsVerified: true, Status: EntityStatus.Paused or EntityStatus.Blocked })
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized(invalidCredentials);

        var account = await _db.Accounts
            .SingleOrDefaultAsync(item => item.Id == matching[0].Id, ct);
        if (account is null)
            return ServiceResult<AccountAccessAppealResponse>.Unauthorized(invalidCredentials);

        return await SubmitAppeal(account, command.Request.Reason, ct);
    }

    private async Task<ServiceResult<AccountAccessAppealResponse>> SubmitAppeal(
        Account account, string reason, CancellationToken ct)
    {
        if (await _db.AccountAccessAppeals.AnyAsync(item =>
                item.AccountId == account.Id &&
                item.AppealStatus == AccountAccessAppealStatus.Pending, ct))
            return ServiceResult<AccountAccessAppealResponse>.Conflict(
                "Tài khoản đã có kháng nghị đang chờ xử lý.");

        var appealResult = AccountAccessAppeal.Submit(account, reason);
        if (!appealResult.IsSuccess || appealResult.Data is null)
            return ServiceResult<AccountAccessAppealResponse>.Failure(appealResult.Message);

        var audit = AuditLog.Record(
            account.Id, "AccountAccessAppealSubmitted", nameof(AccountAccessAppeal), appealResult.Data.Id);
        if (!audit.IsSuccess || audit.Data is null)
            return ServiceResult<AccountAccessAppealResponse>.Error(audit.Message);

        _db.AccountAccessAppeals.Add(appealResult.Data);
        _db.AuditLogs.Add(audit.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<AccountAccessAppealResponse>.Success(ToResponse(appealResult.Data));
    }
}
