using System.Globalization;

namespace TaskMind.Apps.Models.Companies;

public sealed record CompanyStudentNomination(
    string Id,
    string StudentName,
    string StudentCode,
    string InstitutionName,
    string Cohort,
    string AcademicYear,
    string TargetPosition,
    string Skills,
    string Achievement,
    string NominatedBy,
    string NominatedAt,
    CompanyStudentNominationStatus Status,
    string? DecisionReason = null,
    string? TargetCompanyName = null,
    bool StudentConsentConfirmed = false)
{
    public string TargetCompanyLabel => TargetCompanyName ??
        (Status == CompanyStudentNominationStatus.AwaitingSchoolReview
            ? "Chờ nhà trường chuyển tiếp"
            : "Công ty Cổ phần Sao Mai");

    public string StatusLabel => Status switch
    {
        CompanyStudentNominationStatus.AwaitingSchoolReview => "Chờ nhà trường duyệt",
        CompanyStudentNominationStatus.Pending => "Chờ xem xét",
        CompanyStudentNominationStatus.InterviewInvited => "Đã mời phỏng vấn",
        CompanyStudentNominationStatus.Rejected => "Đã từ chối",
        _ => throw new ArgumentOutOfRangeException(nameof(Status), Status, "Trạng thái đề cử không được hỗ trợ.")
    };

    public bool CanManage => Status == CompanyStudentNominationStatus.Pending;
}

