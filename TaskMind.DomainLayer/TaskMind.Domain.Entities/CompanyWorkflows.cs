using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Cores;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.DomainLayer.TaskMind.Domain.Entities;

[Index(nameof(SchoolId), nameof(StudentId), nameof(TargetCompanyId), nameof(TargetPosition))]
public sealed class StudentNomination : AggregateRoot
{
    public Guid SchoolId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(SchoolId))]
    public School School { get; private set; } = null!;
    public Guid StudentId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(StudentId))]
    public Student Student { get; private set; } = null!;
    public Guid? TeacherId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(TeacherId))]
    public Teacher? Teacher { get; private set; }
    public Guid? TargetCompanyId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(TargetCompanyId))]
    public Company? TargetCompany { get; private set; }
    public Guid CreatedByAccountId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(CreatedByAccountId))]
    public Account CreatedByAccount { get; private set; } = null!;
    public string TargetPosition { get; private set; } = string.Empty;
    public string Skills { get; private set; } = string.Empty;
    public string Achievement { get; private set; } = string.Empty;
    public StudentNominationSource Source { get; private set; }
    public StudentNominationStatus WorkflowStatus { get; private set; }
    public string DecisionReason { get; private set; } = string.Empty;
    public bool StudentConsentConfirmed { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; } = DateTimeOffset.UtcNow;

    private StudentNomination() { }

    private StudentNomination(
        Guid schoolId,
        Guid studentId,
        Guid? teacherId,
        Guid? companyId,
        Guid createdByAccountId,
        string targetPosition,
        string skills,
        string achievement,
        StudentNominationSource source,
        StudentNominationStatus status)
    {
        SchoolId = schoolId;
        StudentId = studentId;
        TeacherId = teacherId;
        TargetCompanyId = companyId;
        CreatedByAccountId = createdByAccountId;
        TargetPosition = targetPosition.Trim();
        Skills = skills.Trim();
        Achievement = achievement.Trim();
        Source = source;
        WorkflowStatus = status;
        StudentConsentConfirmed = true;
    }

    public static Result<StudentNomination> Create(
        Guid schoolId,
        Guid studentId,
        Guid? teacherId,
        Guid? companyId,
        Guid createdByAccountId,
        string targetPosition,
        string skills,
        string achievement,
        StudentNominationSource source,
        StudentNominationStatus initialStatus,
        bool studentConsentConfirmed)
    {
        if (schoolId == Guid.Empty || studentId == Guid.Empty || createdByAccountId == Guid.Empty ||
            teacherId == Guid.Empty || companyId == Guid.Empty)
            return Result<StudentNomination>.Failure("Thông tin học viên, cơ sở hoặc người đề cử không hợp lệ.");
        if (string.IsNullOrWhiteSpace(targetPosition) || targetPosition.Length > 200 ||
            string.IsNullOrWhiteSpace(skills) || skills.Length > 2000 ||
            string.IsNullOrWhiteSpace(achievement) || achievement.Length > 4000)
            return Result<StudentNomination>.Failure("Vị trí, kỹ năng và thành tích là bắt buộc và không vượt giới hạn.");
        if (!Enum.IsDefined(source) ||
            initialStatus is not (StudentNominationStatus.Pending or StudentNominationStatus.AwaitingSchoolReview))
            return Result<StudentNomination>.Failure("Nguồn hoặc trạng thái đề cử không hợp lệ.");
        if ((source == StudentNominationSource.Teacher &&
             !((initialStatus == StudentNominationStatus.AwaitingSchoolReview && !companyId.HasValue) ||
               (initialStatus == StudentNominationStatus.Pending && companyId.HasValue))) ||
            (source == StudentNominationSource.Student &&
             (initialStatus != StudentNominationStatus.Pending || !companyId.HasValue)))
            return Result<StudentNomination>.Failure("Nguồn đề cử và trạng thái ban đầu không khớp.");
        if (!studentConsentConfirmed)
            return Result<StudentNomination>.Failure("Cần xác nhận học viên đồng ý chia sẻ hồ sơ.");
        return Result<StudentNomination>.Success(new StudentNomination(
            schoolId, studentId, teacherId, companyId, createdByAccountId,
            targetPosition, skills, achievement, source, initialStatus));
    }

    public Result ForwardToCompany(Guid companyId)
    {
        if (WorkflowStatus != StudentNominationStatus.AwaitingSchoolReview)
            return Result.Failure("Chỉ có thể chuyển tiếp đề cử đang chờ nhà trường xem xét.");
        if (!StudentConsentConfirmed || companyId == Guid.Empty)
            return Result.Failure("Thiếu xác nhận chia sẻ hồ sơ hoặc công ty nhận không hợp lệ.");
        TargetCompanyId = companyId;
        WorkflowStatus = StudentNominationStatus.Pending;
        return Result.Success();
    }

    public Result Decide(StudentNominationStatus status, string? reason)
    {
        if (WorkflowStatus != StudentNominationStatus.Pending)
            return Result.Failure("Chỉ có thể xử lý đề cử đang chờ xem xét.");
        if (status is not (StudentNominationStatus.InterviewInvited or StudentNominationStatus.Rejected))
            return Result.Failure("Quyết định đề cử không hợp lệ.");
        if (status == StudentNominationStatus.Rejected && string.IsNullOrWhiteSpace(reason))
            return Result.Failure("Cần ghi lý do từ chối đề cử.");
        WorkflowStatus = status;
        DecisionReason = reason?.Trim() ?? string.Empty;
        return Result.Success();
    }
}

[Index(nameof(RecipientCompanyId), nameof(Status))]
public sealed class CompanyCollaborationRequest : AggregateRoot
{
    public Guid SenderCompanyId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(SenderCompanyId))]
    public Company SenderCompany { get; private set; } = null!;
    public Guid RecipientCompanyId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(RecipientCompanyId))]
    public Company RecipientCompany { get; private set; } = null!;
    public Guid? ProjectId { get; private set; }
    [System.ComponentModel.DataAnnotations.Schema.ForeignKey(nameof(ProjectId))]
    public Project? Project { get; private set; }
    public CompanyCollaborationType Type { get; private set; }
    public CompanyCollaborationStatus WorkflowStatus { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string DecisionReason { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; } = DateTimeOffset.UtcNow;

    private CompanyCollaborationRequest() { }

    private CompanyCollaborationRequest(
        Guid senderCompanyId,
        Guid recipientCompanyId,
        Guid? projectId,
        CompanyCollaborationType type,
        string title,
        string description)
    {
        SenderCompanyId = senderCompanyId;
        RecipientCompanyId = recipientCompanyId;
        ProjectId = projectId;
        Type = type;
        WorkflowStatus = CompanyCollaborationStatus.Pending;
        Title = title.Trim();
        Description = description.Trim();
    }

    public static Result<CompanyCollaborationRequest> Create(
        Guid senderCompanyId,
        Guid recipientCompanyId,
        Guid? projectId,
        CompanyCollaborationType type,
        string title,
        string description)
    {
        if (senderCompanyId == Guid.Empty || recipientCompanyId == Guid.Empty ||
            senderCompanyId == recipientCompanyId || projectId == Guid.Empty)
            return Result<CompanyCollaborationRequest>.Failure("Thông tin tổ chức hoặc dự án không hợp lệ.");
        if (!Enum.IsDefined(type) ||
            (type == CompanyCollaborationType.ProjectInvitation) != projectId.HasValue)
            return Result<CompanyCollaborationRequest>.Failure("Loại yêu cầu và dự án liên kết không khớp.");
        if (string.IsNullOrWhiteSpace(title) || title.Length > 200 ||
            string.IsNullOrWhiteSpace(description) || description.Length > 4000)
            return Result<CompanyCollaborationRequest>.Failure("Tiêu đề và nội dung yêu cầu là bắt buộc.");
        return Result<CompanyCollaborationRequest>.Success(new CompanyCollaborationRequest(
            senderCompanyId, recipientCompanyId, projectId, type, title, description));
    }

    public Result Decide(CompanyCollaborationStatus status, string? reason = null)
    {
        if (WorkflowStatus != CompanyCollaborationStatus.Pending)
            return Result.Failure("Chỉ có thể xử lý yêu cầu đang chờ.");
        if (status is not (CompanyCollaborationStatus.Accepted or CompanyCollaborationStatus.Rejected))
            return Result.Failure("Quyết định hợp tác không hợp lệ.");
        WorkflowStatus = status;
        DecisionReason = reason?.Trim() ?? string.Empty;
        return Result.Success();
    }
}
