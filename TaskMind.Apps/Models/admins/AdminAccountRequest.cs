namespace TaskMind.Apps.Models.Admins;

public enum AdminAccountRequestKind
{
    Verification,
    AccessAppeal
}

public enum AdminAccountRequestStatus
{
    Pending,
    Approved,
    Rejected
}

public sealed record AdminAccountRequest(
    string Id,
    string AccountId,
    string AccountName,
    string AccountEmail,
    AdminAccountRole AccountRole,
    AdminAccountRequestKind Kind,
    string Description,
    DateTime SubmittedAtUtc,
    AdminAccountRequestStatus Status,
    string? DecisionReason)
{
    public string KindLabel => Kind switch
    {
        AdminAccountRequestKind.Verification => "Xác minh tài khoản",
        AdminAccountRequestKind.AccessAppeal => "Kháng nghị trạng thái",
        _ => throw new ArgumentOutOfRangeException(nameof(Kind), Kind, "Loại yêu cầu không hợp lệ.")
    };

    public string StatusLabel => Status switch
    {
        AdminAccountRequestStatus.Pending => "Chờ xử lý",
        AdminAccountRequestStatus.Approved => "Đã duyệt",
        AdminAccountRequestStatus.Rejected => "Từ chối",
        _ => throw new ArgumentOutOfRangeException(nameof(Status), Status, "Trạng thái yêu cầu không hợp lệ.")
    };

    public bool IsPending => Status == AdminAccountRequestStatus.Pending;

    public string RoleLabel => AccountRole switch
    {
        AdminAccountRole.AdminCompany => "Admin công ty",
        AdminAccountRole.AdminSchool => "Admin trường",
        _ => AccountRole.ToString()
    };

    public string SubmittedAtLabel => SubmittedAtUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
}
