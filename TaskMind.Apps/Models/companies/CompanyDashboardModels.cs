using System.Globalization;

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

public sealed record CompanyReportRow(
    string Category,
    int Total,
    int InProgress,
    int Completed,
    int NeedsAttention);

public enum CompanyCollaborationRequestType
{
    ProjectInvitation,
    ExternalRequest
}

public enum CompanyCollaborationRequestStatus
{
    Pending,
    Accepted,
    Rejected
}

public sealed record CompanyCollaborationRequest(
    string Id,
    CompanyCollaborationRequestType Type,
    string Title,
    string Organization,
    string ProjectName,
    string Description,
    string SubmittedAt,
    CompanyCollaborationRequestStatus Status)
{
    public string TypeLabel => Type switch
    {
        CompanyCollaborationRequestType.ProjectInvitation => "Lời mời tham gia dự án",
        CompanyCollaborationRequestType.ExternalRequest => "Yêu cầu từ bên ngoài",
        _ => throw new ArgumentOutOfRangeException(nameof(Type), Type, "Loại yêu cầu không được hỗ trợ.")
    };

    public string StatusLabel => Status switch
    {
        CompanyCollaborationRequestStatus.Pending => "Chờ xử lý",
        CompanyCollaborationRequestStatus.Accepted => "Đã chấp nhận",
        CompanyCollaborationRequestStatus.Rejected => "Đã từ chối",
        _ => throw new ArgumentOutOfRangeException(nameof(Status), Status, "Trạng thái yêu cầu không được hỗ trợ.")
    };
}

public sealed record CompanyFinancialEntry(
    string Id,
    string Type,
    string Category,
    string Description,
    decimal Amount,
    string Date)
{
    public string AmountLabel =>
        $"{Amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))} VNĐ";
}

public sealed record CompanySkillAssessment(
    string Id,
    string ProjectId,
    string ProjectName,
    string StaffName,
    string Skill,
    int PreviousLevel,
    int NewLevel,
    string Reason,
    string ResponsiblePerson,
    string RecordedAt)
{
    public string ChangeLabel => NewLevel > PreviousLevel ? "Nâng cấp" : "Hạ cấp";
    public string LevelChangeLabel => $"Cấp {PreviousLevel} → Cấp {NewLevel}";
}

public enum CompanyProjectStatus
{
    InProgress,
    Paused,
    Completed,
    Cancelled
}

public sealed record CompanyProjectMember(
    string Name,
    string Role)
{
    public bool IsProjectLead => Role.ToUpperInvariant() is
        "OWNER" or "PROJECT MANAGER" or "PROJECT LEAD" or "TEAM LEAD" or
        "QUẢN LÝ DỰ ÁN" or "TRƯỞNG DỰ ÁN" or "TRƯỞNG NHÓM";
}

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

public sealed record CompanyRecruitmentSalary(decimal Minimum, decimal? Maximum)
{
    public bool IsRange => Maximum.HasValue;
    public string Label => Maximum is decimal maximum
        ? $"{Format(Minimum)} - {Format(maximum)} VNĐ/tháng"
        : $"{Format(Minimum)} VNĐ/tháng";

    private static string Format(decimal amount) =>
        amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
}

public sealed record CompanyManagementRecord(
    string Id,
    string Title,
    string Subtitle,
    string Status,
    string Description,
    string Symbol,
    IReadOnlyList<CompanyManagementDetail> Details,
    IReadOnlyList<CompanyManagementAction> Actions,
    CompanyRecruitmentSalary? RecruitmentSalary = null);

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
