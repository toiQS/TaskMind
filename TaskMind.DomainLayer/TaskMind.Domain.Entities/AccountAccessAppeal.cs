using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

[Index(nameof(AccountId), nameof(AppealStatus))]
[Index(nameof(SubmittedAtUtc))]
public sealed class AccountAccessAppeal : AggregateRoot
{
    public Guid AccountId { get; private set; }
    public Account Account { get; private set; } = null!;
    public EntityStatus AccountStatusAtSubmission { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public AccountAccessAppealStatus AppealStatus { get; private set; } = AccountAccessAppealStatus.Pending;
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public Guid? DecidedByAdminId { get; private set; }
    public Admin? DecidedByAdmin { get; private set; }
    public string? DecisionReason { get; private set; }
    public DateTimeOffset? DecidedAtUtc { get; private set; }

    private AccountAccessAppeal() { }

    private AccountAccessAppeal(Account account, string reason, DateTimeOffset submittedAtUtc)
    {
        AccountId = account.Id;
        Account = account;
        AccountStatusAtSubmission = account.Status;
        Reason = reason.Trim();
        SubmittedAtUtc = submittedAtUtc.ToUniversalTime();
    }


    public static Result<AccountAccessAppeal> Submit(
        Account account,
        string reason,
        DateTimeOffset? submittedAtUtc = null)
    {
        if (account is null || account.Id == Guid.Empty)
            return Result<AccountAccessAppeal>.Failure("Tài khoản kháng nghị không hợp lệ.");
        if (account.Status is not (EntityStatus.Paused or EntityStatus.Blocked))
            return Result<AccountAccessAppeal>.Failure("Chỉ tài khoản đang tạm khóa hoặc bị cấm mới có thể gửi kháng nghị.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 4000)
            return Result<AccountAccessAppeal>.Failure("Lý do kháng nghị bắt buộc và tối đa 4000 ký tự.");

        return Result<AccountAccessAppeal>.Success(new AccountAccessAppeal(
            account, reason, submittedAtUtc ?? DateTimeOffset.UtcNow));
    }

    public Result Decide(
        Admin decidingAdmin,
        Account account,
        AccountAccessAppealStatus decision,
        string reason,
        DateTimeOffset decidedAtUtc)
    {
        if (AppealStatus != AccountAccessAppealStatus.Pending)
            return Result.Failure("Kháng nghị đã được xử lý.");
        if (decidingAdmin is null ||
            decidingAdmin.Id == Guid.Empty ||
            decidingAdmin.Id == AccountId ||
            decidingAdmin.Status != EntityStatus.Active ||
            !decidingAdmin.IsVerified)
            return Result.Failure("Quản trị viên xử lý không hợp lệ.");
        if (account is null || account.Id != AccountId)
            return Result.Failure("Tài khoản không khớp với kháng nghị.");
        if (decision is not (AccountAccessAppealStatus.Accepted or AccountAccessAppealStatus.Rejected))
            return Result.Failure("Quyết định kháng nghị không hợp lệ.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            return Result.Failure("Lý do xử lý bắt buộc và tối đa 500 ký tự.");
        if (decidedAtUtc.ToUniversalTime() < SubmittedAtUtc)
            return Result.Failure("Thời điểm xử lý không thể trước thời điểm gửi kháng nghị.");

        if (decision == AccountAccessAppealStatus.Accepted)
        {
            var restoreResult = account.RestoreAccessAfterAppeal();
            if (!restoreResult.IsSuccess)
                return restoreResult;
        }

        AppealStatus = decision;
        DecidedByAdminId = decidingAdmin.Id;
        DecidedByAdmin = decidingAdmin;
        DecisionReason = reason.Trim();
        DecidedAtUtc = decidedAtUtc.ToUniversalTime();
        return Result.Success();
    }
}
