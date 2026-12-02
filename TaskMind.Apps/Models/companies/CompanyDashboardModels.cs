namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyDashboardMenuItem(
    string Key,
    string Title,
    string Symbol);

public sealed record CompanyDashboardMetric(
    string Title,
    string Value,
    string Caption,
    string Symbol);

public sealed record CompanyActivity(
    string Title,
    string Detail,
    string Status,
    string Time);

public enum CompanyProjectStatus
{
    InProgress,
    Paused,
    Completed,
    Cancelled
}

public sealed record CompanyProjectMember(
    string Name,
    string Role);

public sealed record CompanyProject(
    string Id,
    string Title,
    string Description,
    string Category,
    CompanyProjectStatus Status,
    string CreatedAt,
    string LastUpdated,
    IReadOnlyList<CompanyProjectMember> Members)
{
    public string StatusLabel => Status switch
    {
        CompanyProjectStatus.InProgress => "Đang thực hiện",
        CompanyProjectStatus.Paused => "Tạm dừng",
        CompanyProjectStatus.Completed => "Đã hoàn thành",
        CompanyProjectStatus.Cancelled => "Đã hủy",
        _ => throw new ArgumentOutOfRangeException(nameof(Status), Status, "Trạng thái dự án không được hỗ trợ.")
    };
}

public sealed record CompanyManagementDetail(
    string Label,
    string Value);

public sealed record CompanyManagementAction(
    string Key,
    string Label,
    string ConfirmationText,
    bool RequiresReason);

public sealed record CompanyManagementRecord(
    string Id,
    string Title,
    string Subtitle,
    string Status,
    string Description,
    string Symbol,
    IReadOnlyList<CompanyManagementDetail> Details,
    IReadOnlyList<CompanyManagementAction> Actions);

public sealed record CompanyInformation(
    Guid RequestedByUserId,
    string Name,
    string TaxCode,
    string Field,
    string Email,
    string Phone,
    string Street,
    string City,
    string Country,
    string MembershipPackage,
    string JoinDate,
    string VerificationStatus,
    string OperatingStatus);

public sealed record CompanyConversationMessage(
    string Sender,
    string Content,
    string Time,
    bool IsOutgoing);

public sealed record CompanyConversationMember(
    string Id,
    string Name,
    string Role,
    string Type,
    string? InterviewStatus = null);

public sealed record CompanyConversation(
    string Id,
    string Name,
    string Context,
    string LastMessage,
    string LastMessageTime,
    int UnreadCount,
    IReadOnlyList<CompanyConversationMessage> Messages,
    IReadOnlyList<CompanyConversationMember> Members,
    bool IsDirectConversation = false);
