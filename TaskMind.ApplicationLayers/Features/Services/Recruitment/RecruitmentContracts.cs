using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Enums;
using TaskMind.DomainLayers.Entities.SkillGroups;

namespace TaskMind.ApplicationLayers.Features.Services.Recruitment;

public sealed record CreateJobPostingRequest(
    string Title,
    string Description,
    EmploymentType EmploymentType,
    int Openings,
    DateTime ClosesAtUtc,
    DepartmentType? PositionDepartment = null,
    int? PositionCode = null);

public sealed record InviteToInterviewRequest(
    Guid InterviewerUserId,
    InterviewMode Mode,
    string Location,
    IReadOnlyCollection<DateTime>? SlotsUtc,
    int DurationMinutes);

public sealed record InterviewResultRequest(IReadOnlyCollection<ScoreInput>? Scores, string? Note);

public sealed record RejectApplicationRequest(Guid FailedItemId, string Explanation);

public sealed record JobOfferRequest(DateTime StartDateUtc, string WorkingSchedule);

public sealed record InterviewConfirmationRequest(DateTime SlotUtc);

public sealed record OfferResponseRequest(bool Accept);

public sealed record CompleteHiringRequest(Guid LaborContractId);

public sealed record AddJobSkillRequirementRequest(
    Guid SkillId, SkillLevel MinLevel, bool IsMandatory, string UsedFor);

public sealed record AddInterviewCriterionRequest(
    string Name, string ScoringGuide, int MaxScore, int PassScore);

public sealed record JobSkillRequirementResult(
    Guid Id,
    Guid SkillId,
    SkillLevel MinLevel,
    bool IsMandatory,
    string UsedFor);

public sealed record InterviewCriterionResult(
    Guid Id,
    string Name,
    string ScoringGuide,
    int MaxScore,
    int PassScore);

public sealed record CriterionScoreResult(Guid CriterionId, int Score, string Evidence);

public sealed record InterviewSlotResult(DateTimeOffset StartsAtUtc);

public sealed record RecruitmentInterviewResult(
    Guid Id,
    Guid CandidateUserId,
    Guid InterviewerUserId,
    InterviewMode Mode,
    string Location,
    int DurationMinutes,
    DateTimeOffset? ScheduledAtUtc,
    InterviewStatus Status,
    bool? Passed,
    string? Note,
    IReadOnlyList<InterviewSlotResult> Slots,
    IReadOnlyList<CriterionScoreResult> Scores);

public sealed record RecruitmentJobPostingResult(
    Guid Id,
    Guid CompanyId,
    string Title,
    string Description,
    EmploymentType EmploymentType,
    int Openings,
    DateTimeOffset ClosesAtUtc,
    JobPostingStatus Status,
    DepartmentType? Department,
    int? PositionCode,
    IReadOnlyList<JobSkillRequirementResult> SkillRequirements,
    IReadOnlyList<InterviewCriterionResult> Criteria);

public sealed record RecruitmentApplicationResult(
    Guid Id,
    Guid JobPostingId,
    Guid UserId,
    string? CvFileId,
    DateTimeOffset AppliedAtUtc,
    ApplicationStatus Status,
    DateTimeOffset? StartDateUtc,
    string? WorkingSchedule,
    string? RejectReason,
    Guid? FailedItemId,
    IReadOnlyList<RecruitmentInterviewResult> Interviews);
