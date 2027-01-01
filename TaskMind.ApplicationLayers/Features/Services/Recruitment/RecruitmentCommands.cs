using MediatR;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Recruitment;

public sealed record ListOpenJobPostingsQuery(string? Search, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<RecruitmentJobPostingResult>>>;

public sealed record ListCompanyJobPostingsQuery(
    Guid CompanyId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<RecruitmentJobPostingResult>>>;

public sealed record GetJobPostingQuery(Guid JobPostingId)
    : IRequest<ServiceResult<RecruitmentJobPostingResult>>;

public sealed record CreateJobPostingCommand(Guid CompanyId, CreateJobPostingRequest Request)
    : IRequest<ServiceResult<RecruitmentJobPostingResult>>;

public sealed record PublishJobPostingCommand(Guid JobPostingId) : IRequest<ServiceResult>;

public sealed record CloseJobPostingCommand(Guid JobPostingId) : IRequest<ServiceResult>;

public sealed record CancelJobPostingCommand(Guid JobPostingId) : IRequest<ServiceResult>;

public sealed record AddJobSkillRequirementCommand(
    Guid JobPostingId, AddJobSkillRequirementRequest Request) : IRequest<ServiceResult>;

public sealed record AddInterviewCriterionCommand(
    Guid JobPostingId, AddInterviewCriterionRequest Request) : IRequest<ServiceResult>;

public sealed record ApplyToJobCommand(Guid JobPostingId, string? CvFileId)
    : IRequest<ServiceResult<RecruitmentApplicationResult>>;

public sealed record ListMyJobApplicationsQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<RecruitmentApplicationResult>>>;

public sealed record ListJobApplicationsQuery(
    Guid JobPostingId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<RecruitmentApplicationResult>>>;

public sealed record ListCompanyJobApplicationsQuery(
    Guid CompanyId, string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<RecruitmentApplicationResult>>>;

public sealed record InviteToInterviewCommand(Guid ApplicationId, InviteToInterviewRequest Request)
    : IRequest<ServiceResult>;

public sealed record CancelInterviewCommand(Guid ApplicationId, Guid InterviewId)
    : IRequest<ServiceResult>;

public sealed record RecordInterviewResultCommand(
    Guid ApplicationId, Guid InterviewId, InterviewResultRequest Request)
    : IRequest<ServiceResult>;

public sealed record RejectJobApplicationCommand(Guid ApplicationId, RejectApplicationRequest Request)
    : IRequest<ServiceResult>;

public sealed record OfferJobCommand(Guid ApplicationId, JobOfferRequest Request)
    : IRequest<ServiceResult>;

public sealed record ConfirmInterviewCommand(
    Guid ApplicationId, Guid InterviewId, InterviewConfirmationRequest Request)
    : IRequest<ServiceResult>;

public sealed record DeclineInterviewCommand(
    Guid ApplicationId, Guid InterviewId, string? Reason)
    : IRequest<ServiceResult>;

public sealed record RespondToJobOfferCommand(Guid ApplicationId, bool Accept)
    : IRequest<ServiceResult>;

public sealed record WithdrawJobApplicationCommand(Guid ApplicationId) : IRequest<ServiceResult>;

public sealed record CompleteJobHiringCommand(Guid ApplicationId, Guid LaborContractId)
    : IRequest<ServiceResult>;
