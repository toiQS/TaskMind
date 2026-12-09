namespace TaskMind.Apps.Models.Admins;

public sealed record AdminAccountRecord(
    Guid Id,
    string DisplayName,
    string Email,
    AdminAccountRole Role,
    AdminAccountStatus Status,
    bool IsVerified,
    DateTime CreatedAtUtc,
    string? Organization,
    Guid? LinkedUserId,
    string? LastActionReason)
{
    public string RoleLabel => Role switch
    {
        AdminAccountRole.AdminCompany => "Admin công ty",
        AdminAccountRole.AdminSchool => "Admin trường",
        _ => Role.ToString()
    };

    public string StatusLabel => Status switch
    {
        AdminAccountStatus.Active => "Đang hoạt động",
        AdminAccountStatus.Paused => "Tạm khóa",
        AdminAccountStatus.Blocked => "Bị cấm",
        AdminAccountStatus.Deleted => "Đã xóa",
        _ => throw new ArgumentOutOfRangeException(nameof(Status), Status, "Trạng thái tài khoản không hợp lệ.")
    };

    public string VerificationLabel => IsVerified ? "Đã xác minh" : "Chưa xác minh";
    public string CreatedAtLabel => CreatedAtUtc.ToLocalTime().ToString("dd/MM/yyyy");
    public bool CanChangeStatus => Status != AdminAccountStatus.Deleted;
    public string OrganizationLabel => Organization ?? "—";
    public string LinkedUserIdLabel => LinkedUserId?.ToString() ?? "—";
    public string LastActionReasonLabel => LastActionReason ?? "Chưa có";
}
