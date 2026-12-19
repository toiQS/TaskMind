namespace TaskMind.Apps.Models.Admins;

public sealed record AccountRequestSubmitter(Guid AccountId, string DisplayName, string Email)
{
    public string RelationshipLabel => "Chủ tài khoản";
}

public sealed record AdminAccountRequest(
    Guid Id,
    AccountRequestSubmitter Requester,
    Guid SubjectAccountId,
    string SubjectAccountName,
    string SubjectAccountEmail,
    AdminAccountRole SubjectAccountRole,
    string Reason,
    DateTime SubmittedAtUtc,
    AdminAccountRequestStatus Status,
    string? DecisionReason)
{
    public AdminAccountStatus? AccountStatusAtSubmission { get; init; }
    public DateTime? AccountCreatedAtUtc { get; init; }
    public string? OrganizationAtSubmission { get; init; }
    public string? LastActionReasonAtSubmission { get; init; }
    public DateTime? DecisionAtUtc { get; init; }

    public string ReferenceCode => $"APL-{Id.ToString("N")[..8].ToUpperInvariant()}";
    public string RequestTypeLabel => "Kháng nghị trạng thái tài khoản";
    public string PurposeLabel => "Đề nghị rà soát quyết định tạm khóa hoặc cấm tài khoản.";
    public string RequestedOutcomeLabel => "Khôi phục quyền truy cập nếu kháng nghị hợp lệ.";
    public string SubjectAccountIdLabel => SubjectAccountId.ToString();

    public string StatusLabel => Status switch
    {
        AdminAccountRequestStatus.Pending => "Chờ xử lý",
        AdminAccountRequestStatus.Approved => "Đã chấp nhận",
        AdminAccountRequestStatus.Rejected => "Đã từ chối",
        _ => throw new ArgumentOutOfRangeException(nameof(Status), Status, "Trạng thái kháng nghị không hợp lệ.")
    };

    public string AccountStatusAtSubmissionLabel => AccountStatusAtSubmission switch
    {
        AdminAccountStatus.Active => "Đang hoạt động",
        AdminAccountStatus.Paused => "Tạm khóa",
        AdminAccountStatus.Blocked => "Bị cấm",
        AdminAccountStatus.Deleted => "Đã xóa",
        null => "Không có dữ liệu",
        _ => throw new ArgumentOutOfRangeException(
            nameof(AccountStatusAtSubmission), AccountStatusAtSubmission, "Trạng thái tài khoản không hợp lệ.")
    };

    public string AccountCreatedAtLabel =>
        AccountCreatedAtUtc?.ToLocalTime().ToString("dd/MM/yyyy HH:mm") ?? "Không có dữ liệu";

    public string OrganizationAtSubmissionLabel =>
        string.IsNullOrWhiteSpace(OrganizationAtSubmission) ? "Tài khoản cá nhân" : OrganizationAtSubmission;

    public bool IsPending => Status == AdminAccountRequestStatus.Pending;
    public bool HasPreviousAction => !string.IsNullOrWhiteSpace(LastActionReasonAtSubmission);
    public bool HasDecision => Status != AdminAccountRequestStatus.Pending;
    public bool HasDecisionReason => !string.IsNullOrWhiteSpace(DecisionReason);
    public string DecisionAtLabel =>
        DecisionAtUtc?.ToLocalTime().ToString("dd/MM/yyyy HH:mm") ?? "Chưa có thời điểm xử lý";

    public string RoleLabel => SubjectAccountRole switch
    {
        AdminAccountRole.Admin => "Quản trị hệ thống",
        AdminAccountRole.AdminCompany => "Admin công ty",
        AdminAccountRole.AdminSchool => "Admin trường",
        AdminAccountRole.Staff => "Nhân viên",
        AdminAccountRole.Teacher => "Giảng viên",
        AdminAccountRole.Student => "Học viên",
        AdminAccountRole.User => "Cá nhân",
        _ => throw new ArgumentOutOfRangeException(
            nameof(SubjectAccountRole), SubjectAccountRole, "Vai trò tài khoản không hợp lệ.")
    };

    public string SubmittedAtLabel => SubmittedAtUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
}
