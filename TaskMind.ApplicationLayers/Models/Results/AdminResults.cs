using System.ComponentModel.DataAnnotations;
using TaskMind.ApplicationLayers.Models.Dtos;
using TaskMind.ApplicationLayers.Models.Requests;

namespace TaskMind.ApplicationLayers.Models.Results;

#region Account
/// <summary>Account appeal details, including the owner, submitted account state, and decision.</summary>
public sealed record AccountAccessAppealResponse(
    Guid Id,
    Guid RequesterAccountId,
    string RequesterDisplayName,
    string RequesterEmail,
    Guid SubjectAccountId,
    string SubjectAccountName,
    string SubjectAccountEmail,
    string SubjectAccountRole,
    string AccountStatusAtSubmission,
    string Reason,
    string Status,
    DateTimeOffset SubmittedAtUtc,
    string? DecisionReason,
    DateTimeOffset? DecidedAtUtc,
    Guid? DecidedByAdminId);
#endregion

#region Admin
/// <summary>
///     Account record used for administration and moderation.
/// <para>VI: Bản ghi tài khoản dùng trong quản trị và kiểm duyệt.</para>
/// </summary>
public sealed record AdminAccountResult(Guid Id, string Email, string DisplayName, string Role, string Status);

public sealed record AdminAccountDetailResult(
    Guid Id,
    string Email,
    string DisplayName,
    string NickName,
    string PhoneNumber,
    string ImageUrl,
    string Bio,
    string? Street,
    string? City,
    string? Country,
    string Role,
    string Status,
    bool IsVerified,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>
///     Category or skill taxonomy entry managed by an administrator.
/// <para>VI: Mục danh mục hoặc kỹ năng do quản trị viên quản lý.</para>
/// </summary>
public sealed record AdminCategoryResult(Guid Id, string Name, string Description, string Status);
#endregion

#region Audit
/// <summary>
///     Audit event returned when an administrator reviews changes or protected conversations.
/// <para>VI: Sự kiện kiểm toán trả về khi quản trị viên xem xét thay đổi hoặc hội thoại được
///     bảo vệ.</para>
/// </summary>
public sealed record AuditLogResult(Guid Id, string Actor, string Action, string Resource, DateTimeOffset OccurredAt);
#endregion

#region Invoice
/// <summary>
///     Invoice details and related payment information.
/// <para>VI: Hóa đơn và thông tin thanh toán liên quan.</para>
/// </summary>
public sealed record InvoiceResult(Guid Id, string Number, string CustomerName, decimal Amount, string Status, DateOnly DueDate);
#endregion

#region Organization
/// <summary>
///     Organization management record displayed in the administrator console.
/// <para>VI: Hồ sơ quản lý tổ chức hiển thị trong trang quản trị.</para>
/// </summary>
public sealed record OrganizationManagementResult(Guid Id, string Name, string OrganizationType, string Status, DateTimeOffset UpdatedAt);
#endregion

#region Service
/// <summary>
///     A service package managed by the platform and assigned to organizations.
/// <para>VI: Gói dịch vụ được quản lý và gán cho tổ chức.</para>
/// </summary>
public sealed record ServicePackageResult(Guid Id, string Name, decimal Price, string BillingPeriod, bool IsActive);
#endregion

#region Workflow
/// <summary>
///     Workflow item and current owner/state shown in the administration workspace.
/// <para>VI: Mục quy trình cùng người phụ trách và trạng thái hiện tại trong không gian quản
///     trị.</para>
/// </summary>
public sealed record WorkflowResult(Guid Id, string Title, string Category, string Status, DateTimeOffset? DueAt);
#endregion
