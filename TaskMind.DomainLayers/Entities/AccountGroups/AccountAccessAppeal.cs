using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.AccountGroups;

public sealed class AccountAccessAppeal : EntityBase
{
    public Guid RequesterAccountId { get; private set; }
    public Guid SubjectAccountId { get; private set; }
    public EntityStatus AccountStatusAtSubmission { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public AccountAccessAppealStatus Progress { get; private set; }
    public string? DecisionReason { get; private set; }
    public DateTime? DecidedAtUtc { get; private set; }
    public Guid? DecidedByAdminId { get; private set; }

    private AccountAccessAppeal() { }

    public static ServiceResult<AccountAccessAppeal> Create(User subject, Guid requesterAccountId, string reason)
    {
        if (subject is null || subject.Status != EntityStatus.Blocked || requesterAccountId != subject.Id)
            return ServiceResult<AccountAccessAppeal>.Failure("Chỉ chủ tài khoản bị khóa mới có thể gửi kháng nghị.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 4000)
            return ServiceResult<AccountAccessAppeal>.Failure("Lý do kháng nghị bắt buộc và tối đa 4000 ký tự.");

        return ServiceResult<AccountAccessAppeal>.Success(new AccountAccessAppeal
        {
            RequesterAccountId = requesterAccountId,
            SubjectAccountId = subject.Id,
            AccountStatusAtSubmission = subject.Status,
            Reason = reason.Trim(),
            Progress = AccountAccessAppealStatus.Pending
        });
    }

    public ServiceResult Decide(Guid adminId, bool approve, string reason, DateTime nowUtc)
    {
        if (Progress != AccountAccessAppealStatus.Pending)
            return ServiceResult.Conflict("Kháng nghị đã được xử lý.");
        if (adminId == Guid.Empty || string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 500)
            return ServiceResult.Failure("Quản trị viên và lý do quyết định không hợp lệ.");
        Progress = approve ? AccountAccessAppealStatus.Approved : AccountAccessAppealStatus.Rejected;
        DecisionReason = reason.Trim();
        DecidedByAdminId = adminId;
        DecidedAtUtc = nowUtc;
        MarkUpdated();
        return ServiceResult.Success(approve ? "Đã chấp nhận kháng nghị." : "Đã từ chối kháng nghị.");
    }
}
