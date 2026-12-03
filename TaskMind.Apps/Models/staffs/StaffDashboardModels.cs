namespace TaskMind.Apps.Models.Staffs;

public sealed record StaffSectionMenuItem(string Key, string Title, string Symbol);

public sealed record StaffOverviewMetric(string Title, string Value, string Caption, string Symbol);

public sealed record StaffActivity(string Title, string Detail, string Status, string Time);

public sealed record StaffProject(
    string Id,
    string Title,
    string Description,
    string Role,
    string Status,
    string UpdatedAt,
    int ProgressPercent,
    IReadOnlyList<StaffProjectMember> Members,
    IReadOnlyList<StaffProjectMilestone> Milestones,
    IReadOnlyList<StaffProjectEnvironment> Environments);

public sealed record StaffProjectMember(string Name, string Role, string Initials);

public sealed record StaffProjectMilestoneRequirement(
    string Id,
    string Title,
    int Weight,
    bool IsCompleted,
    string AssigneeName)
{
    public string StatusLabel => IsCompleted ? "Đã hoàn thành" : "Chưa hoàn thành";
}

public sealed record StaffProjectMilestone(
    string Title,
    string UpdatedAt,
    IReadOnlyList<StaffProjectMilestoneRequirement> Requirements)
{
    public int TotalWeight => Requirements.Sum(requirement => requirement.Weight);
    public int CompletedWeight => Requirements
        .Where(requirement => requirement.IsCompleted)
        .Sum(requirement => requirement.Weight);
    public int ProgressPercent => TotalWeight == 0
        ? 0
        : (int)Math.Round((double)CompletedWeight / TotalWeight * 100, MidpointRounding.AwayFromZero);
    public string Status => ProgressPercent switch
    {
        0 => "Chưa bắt đầu",
        100 => "Hoàn thành",
        _ => "Đang thực hiện"
    };
    public string ProgressDetailsLabel =>
        $"{Requirements.Count(requirement => requirement.IsCompleted)}/{Requirements.Count} yêu cầu · {CompletedWeight}/{TotalWeight} điểm";
    public string AssigneesLabel => Requirements
        .Select(requirement => requirement.AssigneeName)
        .Where(name => !string.IsNullOrWhiteSpace(name))
        .Distinct(StringComparer.Ordinal)
        .ToArray() is { Length: > 0 } assignees
        ? string.Join(", ", assignees)
        : "Chưa phân công";
}

public sealed record StaffProjectDiffLine(string Kind, string OldLine, string NewLine, string Text);

public sealed record StaffProjectChange(
    string Path,
    string Status,
    int Additions,
    int Deletions,
    IReadOnlyList<StaffProjectDiffLine> DiffLines);

public sealed record StaffProjectHistoryEntry(
    string Author,
    string Message,
    string Time,
    int FilesChanged);

public sealed record StaffProjectEnvironment(
    string Key,
    string Title,
    string SourcePath,
    IReadOnlyList<StaffProjectChange> Changes,
    IReadOnlyList<StaffProjectHistoryEntry> History,
    IReadOnlyList<string> Logs);

public sealed record StaffProjectFileVersion(
    string FileName,
    string TargetPath,
    string Version,
    string UploadedBy,
    string Description,
    DateTime UploadedAt,
    string Content,
    bool IsHidden);

public sealed record StaffConversation(
    string Name,
    string Context,
    string LastMessage,
    string LastMessageTime,
    int UnreadCount,
    IReadOnlyList<StaffConversationMessage> Messages,
    IReadOnlyList<StaffConversationMember> Members);

public sealed record StaffConversationMessage(string Sender, string Content, string Time, bool IsOutgoing);

public sealed record StaffConversationMember(string Name, string Role);

public sealed record StaffProfileField(string Label, string Value);

public enum StaffPositionLevel
{
    Staff = 1,
    TeamLead = 2,
    Manager = 3,
    Director = 4,
    Executive = 5
}

public sealed record StaffUserContext(
    string Name,
    string Email,
    string PositionTitle,
    StaffPositionLevel PositionLevel,
    string CompanyName)
{
    public bool CanManageRecruitment => (int)PositionLevel >= (int)StaffPositionLevel.Manager;
    public string PositionLevelLabel => PositionLevel switch
    {
        StaffPositionLevel.Staff => "Nhân viên",
        StaffPositionLevel.TeamLead => "Trưởng nhóm",
        StaffPositionLevel.Manager => "Quản lý",
        StaffPositionLevel.Director => "Giám đốc",
        StaffPositionLevel.Executive => "Ban điều hành",
        _ => throw new ArgumentOutOfRangeException(nameof(PositionLevel), PositionLevel, "Cấp bậc nhân sự không được hỗ trợ.")
    };
}

public sealed record StaffRecruitmentCandidateApplication(
    string Id,
    string CandidateName,
    string Email,
    string Position,
    string AppliedAt,
    string Status,
    string Experience,
    string Skills,
    bool IsInvited = false)
{
    public string StatusLabel => Status switch
    {
        "Submitted" => "Đã nộp",
        "UnderReview" => "Đang xem xét",
        "Shortlisted" => "Vào vòng phỏng vấn",
        "Accepted" => "Đã chấp nhận",
        "Rejected" => "Đã từ chối",
        _ => throw new ArgumentOutOfRangeException(nameof(Status), Status, "Trạng thái hồ sơ không được hỗ trợ.")
    };
}
