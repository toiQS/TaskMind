using System.ComponentModel.DataAnnotations;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.ApplicationLayers.Models.Requests;

#region Account
/// <summary>Account credentials used to read an appeal without an authenticated session.</summary>
public sealed record AccountAccessAppealCredentialRequest
{
    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }
}
#endregion

#region Active
/// <summary>
///     Enables or disables a managed catalog entry.
/// <para>VI: Bật hoặc tắt một mục trong danh mục được quản lý.</para>
/// </summary>
public sealed record ActiveStateRequest(bool IsActive);
#endregion

#region Admin
/// <summary>
///     Updates an account's status, assigned roles and administrative reason.
/// <para>VI: Cập nhật trạng thái tài khoản hoặc vai trò được cấp.</para>
/// </summary>
public sealed record AdminAccountUpdateRequest(string Status, IReadOnlyList<string> Roles, string Reason);

/// <summary>
///     Fields used to create or update an administrative category.
/// <para>VI: Tạo hoặc cập nhật danh mục quản trị.</para>
/// </summary>
public sealed record AdminCategoryRequest(string Name, string Description);

public sealed record AdminWorkflowDecisionRequest(AdminWorkflowStatus Status, string Reason);
#endregion

#region Create
/// <summary>
///     Creates a subscription invoice for an organization and billing period.
/// <para>VI: Tạo hóa đơn đăng ký cho tổ chức và chu kỳ thanh toán.</para>
/// </summary>
public sealed record CreateInvoiceRequest(
    decimal Amount,
    string Currency,
    string BillingPeriod,
    DateOnly DueDate,
    string Description);
#endregion

#region Decide
/// <summary>Administrator decision and required explanation for an account access appeal.</summary>
public sealed record DecideAccountAccessAppealRequest
{
    [Required, StringLength(20)]
    public required string Decision { get; init; }

    [Required, StringLength(500, MinimumLength = 1)]
    public required string Reason { get; init; }
}
#endregion

#region Invoice
/// <summary>
///     Request to change an invoice status and include an optional note.
/// <para>VI: Yêu cầu thay đổi trạng thái hóa đơn.</para>
/// </summary>
public sealed record InvoiceStatusRequest(string Status, string Note);
#endregion

#region Moderation
/// <summary>
///     Decision and reason used to moderate a submitted record.
/// <para>VI: Quyết định và lý do dùng để kiểm duyệt hồ sơ đã gửi.</para>
/// </summary>
public sealed record ModerationDecisionRequest(string Decision, string Reason);
#endregion

#region Organization
/// <summary>
///     Changes an organization's status and records an optional reason.
/// <para>VI: Thay đổi trạng thái tổ chức và lưu lý do tùy chọn.</para>
/// </summary>
public sealed record OrganizationStatusRequest(string Status, string Reason);
#endregion

#region Service
/// <summary>
///     Fields used to create or update a service package.
/// <para>VI: Tạo hoặc cập nhật gói dịch vụ.</para>
/// </summary>
public sealed record ServicePackageRequest(string Name, string Description, decimal Price, string BillingPeriod, bool IsActive);
#endregion

#region Submit
/// <summary>Reason submitted by the owner of a restricted account to appeal its restriction.</summary>
public sealed record SubmitAccountAccessAppealRequest
{
    [Required, StringLength(4000, MinimumLength = 1)]
    public required string Reason { get; init; }
}

/// <summary>Credentials and reason used to submit an appeal without an active account session.</summary>
public sealed record SubmitRestrictedAccountAccessAppealRequest
{
    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }

    [Required, StringLength(4000, MinimumLength = 1)]
    public required string Reason { get; init; }
}
#endregion

#region Workflow
/// <summary>
///     Workflow proposal or follow-up request for administrators.
/// <para>VI: Đề xuất quy trình hoặc yêu cầu xử lý dành cho quản trị viên.</para>
/// </summary>
public sealed record WorkflowRequest(string Title, string Category, string Description, DateTimeOffset? DueAt);
#endregion
