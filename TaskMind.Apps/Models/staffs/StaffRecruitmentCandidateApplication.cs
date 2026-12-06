namespace TaskMind.Apps.Models.Staffs;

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
