using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.DomainLayers.Entities.SkillGroups;

public sealed class SkillReflectionRequest : EntityBase
{
    public Guid CompanyId { get; private set; }
    public Guid StaffUserId { get; private set; }
    public Guid SkillId { get; private set; }
    public Guid RequestedByUserId { get; private set; }
    public string Evidence { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public Guid? AssessmentTestPaperId { get; private set; }
    public SkillReflectionStatus Progress { get; private set; }
    public string? RejectionReason { get; private set; }

    private SkillReflectionRequest() { }

    public static ServiceResult<SkillReflectionRequest> Create(
        Guid companyId, Guid staffUserId, Guid skillId, Guid requestedByUserId, string evidence, string message)
    {
        if (companyId == Guid.Empty || staffUserId == Guid.Empty ||
            skillId == Guid.Empty || requestedByUserId == Guid.Empty)
            return ServiceResult<SkillReflectionRequest>.Failure("Thông tin công ty, nhân viên hoặc kỹ năng không hợp lệ.");
        if (string.IsNullOrWhiteSpace(evidence) || evidence.Trim().Length > 2000)
            return ServiceResult<SkillReflectionRequest>.Failure("Minh chứng bắt buộc và tối đa 2000 ký tự.");
        if (string.IsNullOrWhiteSpace(message) || message.Trim().Length > 1000)
            return ServiceResult<SkillReflectionRequest>.Failure("Lời nhắn bắt buộc và tối đa 1000 ký tự.");

        return ServiceResult<SkillReflectionRequest>.Success(new SkillReflectionRequest
        {
            CompanyId = companyId,
            StaffUserId = staffUserId,
            SkillId = skillId,
            RequestedByUserId = requestedByUserId,
            Evidence = evidence.Trim(),
            Message = message.Trim(),
            Progress = SkillReflectionStatus.Pending
        });
    }

    public ServiceResult AssignAssessment(TestPaper paper)
    {
        if (Progress != SkillReflectionStatus.Pending)
            return ServiceResult.Conflict("Yêu cầu không còn chờ giao bài đánh giá.");
        if (paper is null || paper.SkillId != SkillId || !paper.IsApproved || paper.Status != EntityStatus.Active)
            return ServiceResult.Failure("Đề đánh giá không khả dụng hoặc không khớp kỹ năng.");
        AssessmentTestPaperId = paper.Id;
        MarkUpdated();
        return ServiceResult.Success("Đã giao bài đánh giá.");
    }

    public ServiceResult Decide(bool approved, string? reason)
    {
        if (Progress != SkillReflectionStatus.Pending)
            return ServiceResult.Conflict("Yêu cầu đã được xử lý.");
        if (!approved && string.IsNullOrWhiteSpace(reason))
            return ServiceResult.Failure("Phải nêu lý do từ chối.");
        Progress = approved ? SkillReflectionStatus.Approved : SkillReflectionStatus.Rejected;
        RejectionReason = approved ? null : reason!.Trim();
        MarkUpdated();
        return ServiceResult.Success(approved ? "Đã duyệt đánh giá kỹ năng." : "Đã từ chối đánh giá kỹ năng.");
    }
}
