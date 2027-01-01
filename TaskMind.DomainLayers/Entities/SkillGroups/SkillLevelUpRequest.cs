using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.SkillGroups;

public sealed class SkillLevelUpRequest : EntityBase
{
    public Guid UserId { get; private set; }
    public Guid SkillId { get; private set; }
    public SkillLevel? CurrentLevel { get; private set; }
    public SkillLevel RequestedLevel { get; private set; }
    public string Evidence { get; private set; } = string.Empty;
    public Guid? AssessmentSubmissionId { get; private set; }
    public SkillLevelRequestStatus Progress { get; private set; }
    public string? RejectionReason { get; private set; }

    private SkillLevelUpRequest() { }

    public static ServiceResult<SkillLevelUpRequest> Create(
        Guid userId,
        Guid skillId,
        SkillLevel? currentLevel,
        string evidence,
        Guid? assessmentSubmissionId)
    {
        if (userId == Guid.Empty || skillId == Guid.Empty)
            return ServiceResult<SkillLevelUpRequest>.Failure("Người dùng hoặc kỹ năng không hợp lệ.");
        if (string.IsNullOrWhiteSpace(evidence) || evidence.Trim().Length > 2000)
            return ServiceResult<SkillLevelUpRequest>.Failure("Minh chứng bắt buộc và tối đa 2000 ký tự.");
        if (currentLevel is { } level && !Enum.IsDefined(level))
            return ServiceResult<SkillLevelUpRequest>.Failure("Cấp kỹ năng hiện tại không hợp lệ.");
        if (currentLevel == SkillLevel.Expert)
            return ServiceResult<SkillLevelUpRequest>.Conflict("Kỹ năng đã ở cấp cao nhất.");

        var requestedLevel = currentLevel is { } current
            ? current.Next()
            : SkillLevel.Beginner;
        return ServiceResult<SkillLevelUpRequest>.Success(new SkillLevelUpRequest
        {
            UserId = userId,
            SkillId = skillId,
            CurrentLevel = currentLevel,
            RequestedLevel = requestedLevel,
            Evidence = evidence.Trim(),
            AssessmentSubmissionId = assessmentSubmissionId,
            Progress = SkillLevelRequestStatus.Pending
        });
    }

    public ServiceResult LinkAssessmentSubmission(Guid submissionId)
    {
        if (Progress != SkillLevelRequestStatus.Pending)
            return ServiceResult.Conflict("Yêu cầu không còn chờ minh chứng.");
        if (submissionId == Guid.Empty)
            return ServiceResult.Failure("Bài đánh giá không hợp lệ.");
        AssessmentSubmissionId = submissionId;
        MarkUpdated();
        return ServiceResult.Success("Đã liên kết minh chứng đánh giá.");
    }

    internal ServiceResult Decide(bool approved, string? reason)
    {
        if (Progress != SkillLevelRequestStatus.Pending)
            return ServiceResult.Conflict("Yêu cầu đã được xử lý.");
        if (!approved && string.IsNullOrWhiteSpace(reason))
            return ServiceResult.Failure("Phải nêu lý do từ chối.");
        Progress = approved ? SkillLevelRequestStatus.Approved : SkillLevelRequestStatus.Rejected;
        RejectionReason = approved ? null : reason!.Trim();
        MarkUpdated();
        return ServiceResult.Success(approved ? "Đã duyệt yêu cầu cấp độ." : "Đã từ chối yêu cầu cấp độ.");
    }
}
