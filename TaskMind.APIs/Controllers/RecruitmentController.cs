using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskMind.ApplicationLayers.Features.Services.Recruitment;

namespace TaskMind.APIs.Controllers;

/// <summary>Recruitment workflows backed by the domain posting, application and interview entities.</summary>
public sealed class RecruitmentController(IMediator mediator) : ApiScaffoldControllerBase(mediator)
{
    [HttpGet("job-postings")]
    [AllowAnonymous]
    [EndpointSummary("List open jobs / Liệt kê việc làm đang mở")]
    public Task<ActionResult<ApiResult<PageResult<RecruitmentJobPostingResult>>>> ListOpenJobs(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListOpenJobPostingsQuery(search, page, pageSize), result => result, cancellationToken);

    [HttpGet("companies/{companyId:guid}/job-postings")]
    [EndpointSummary("List company jobs / Liệt kê tin tuyển dụng công ty")]
    public Task<ActionResult<ApiResult<PageResult<RecruitmentJobPostingResult>>>> ListCompanyJobs(
        Guid companyId,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListCompanyJobPostingsQuery(companyId, status, page, pageSize),
            result => result, cancellationToken);

    [HttpPost("companies/{companyId:guid}/job-postings")]
    [EndpointSummary("Create job posting / Tạo tin tuyển dụng")]
    public Task<ActionResult<ApiResult<RecruitmentJobPostingResult>>> CreateJob(
        Guid companyId,
        [FromBody] CreateJobPostingRequest request,
        CancellationToken cancellationToken) =>
        Execute(new CreateJobPostingCommand(companyId, request), result => result, cancellationToken);

    [HttpGet("job-postings/{jobId:guid}")]
    [AllowAnonymous]
    [EndpointSummary("Get job posting / Lấy tin tuyển dụng")]
    public Task<ActionResult<ApiResult<RecruitmentJobPostingResult>>> GetJob(
        Guid jobId, CancellationToken cancellationToken) =>
        Execute(new GetJobPostingQuery(jobId), result => result, cancellationToken);

    [HttpPost("job-postings/{jobId:guid}/publish")]
    [EndpointSummary("Publish job posting / Đăng tin tuyển dụng")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> PublishJob(
        Guid jobId, CancellationToken cancellationToken) =>
        Run(new PublishJobPostingCommand(jobId), jobId, cancellationToken);

    [HttpPost("job-postings/{jobId:guid}/close")]
    [EndpointSummary("Close job posting / Đóng tin tuyển dụng")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> CloseJob(
        Guid jobId, CancellationToken cancellationToken) =>
        Run(new CloseJobPostingCommand(jobId), jobId, cancellationToken);

    [HttpPost("job-postings/{jobId:guid}/cancel")]
    [EndpointSummary("Cancel job posting / Hủy tin tuyển dụng")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> CancelJob(
        Guid jobId, CancellationToken cancellationToken) =>
        Run(new CancelJobPostingCommand(jobId), jobId, cancellationToken);

    [HttpPost("job-postings/{jobId:guid}/skill-requirements")]
    [EndpointSummary("Add job skill requirement / Thêm yêu cầu kỹ năng")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> AddSkillRequirement(
        Guid jobId,
        [FromBody] AddJobSkillRequirementRequest request,
        CancellationToken cancellationToken) =>
        Run(new AddJobSkillRequirementCommand(jobId, request), jobId, cancellationToken);

    [HttpPost("job-postings/{jobId:guid}/interview-criteria")]
    [EndpointSummary("Add interview criterion / Thêm tiêu chí phỏng vấn")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> AddInterviewCriterion(
        Guid jobId,
        [FromBody] AddInterviewCriterionRequest request,
        CancellationToken cancellationToken) =>
        Run(new AddInterviewCriterionCommand(jobId, request), jobId, cancellationToken);

    [HttpPost("job-postings/{jobId:guid}/applications")]
    [EndpointSummary("Apply to job / Ứng tuyển việc làm")]
    public Task<ActionResult<ApiResult<RecruitmentApplicationResult>>> Apply(
        Guid jobId,
        [FromBody] ApplyToJobRequest request,
        CancellationToken cancellationToken) =>
        Execute(new ApplyToJobCommand(jobId, request.CvFileId), result => result, cancellationToken);

    [HttpGet("me/job-applications")]
    [EndpointSummary("List my applications / Liệt kê đơn ứng tuyển của tôi")]
    public Task<ActionResult<ApiResult<PageResult<RecruitmentApplicationResult>>>> ListMyApplications(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListMyJobApplicationsQuery(page, pageSize), result => result, cancellationToken);

    [HttpGet("job-postings/{jobId:guid}/applications")]
    [EndpointSummary("List job applicants / Liệt kê ứng viên")]
    public Task<ActionResult<ApiResult<PageResult<RecruitmentApplicationResult>>>> ListJobApplications(
        Guid jobId,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListJobApplicationsQuery(jobId, status, page, pageSize), result => result, cancellationToken);

    [HttpGet("companies/{companyId:guid}/job-applications")]
    [EndpointSummary("List company applications / Liệt kê đơn ứng tuyển của công ty")]
    public Task<ActionResult<ApiResult<PageResult<RecruitmentApplicationResult>>>> ListCompanyApplications(
        Guid companyId,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListCompanyJobApplicationsQuery(companyId, status, page, pageSize),
            result => result, cancellationToken);

    [HttpPost("job-applications/{applicationId:guid}/withdraw")]
    [EndpointSummary("Withdraw application / Rút đơn ứng tuyển")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> WithdrawApplication(
        Guid applicationId, CancellationToken cancellationToken) =>
        Run(new WithdrawJobApplicationCommand(applicationId), applicationId, cancellationToken);

    [HttpPost("job-applications/{applicationId:guid}/interviews/{interviewId:guid}/confirm")]
    [EndpointSummary("Confirm interview / Xác nhận lịch phỏng vấn")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> ConfirmInterview(
        Guid applicationId,
        Guid interviewId,
        [FromBody] InterviewConfirmationRequest request,
        CancellationToken cancellationToken) =>
        Run(new ConfirmInterviewCommand(applicationId, interviewId, request), interviewId, cancellationToken);

    [HttpPost("job-applications/{applicationId:guid}/interviews/{interviewId:guid}/decline")]
    [EndpointSummary("Decline interview / Từ chối lịch phỏng vấn")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> DeclineInterview(
        Guid applicationId,
        Guid interviewId,
        [FromBody] InterviewDeclineRequest request,
        CancellationToken cancellationToken) =>
        Run(new DeclineInterviewCommand(applicationId, interviewId, request.Reason), interviewId, cancellationToken);

    [HttpPost("job-applications/{applicationId:guid}/offer-response")]
    [EndpointSummary("Respond to offer / Phản hồi lời mời nhận việc")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> RespondToOffer(
        Guid applicationId,
        [FromBody] OfferResponseRequest request,
        CancellationToken cancellationToken) =>
        Run(new RespondToJobOfferCommand(applicationId, request.Accept), applicationId, cancellationToken);

    [HttpPost("job-applications/{applicationId:guid}/interviews")]
    [EndpointSummary("Invite to interview / Mời phỏng vấn")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> InviteToInterview(
        Guid applicationId,
        [FromBody] InviteToInterviewRequest request,
        CancellationToken cancellationToken) =>
        Run(new InviteToInterviewCommand(applicationId, request), applicationId, cancellationToken);

    [HttpPost("job-applications/{applicationId:guid}/interviews/{interviewId:guid}/cancel")]
    [EndpointSummary("Cancel interview / Hủy lịch phỏng vấn")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> CancelInterview(
        Guid applicationId, Guid interviewId, CancellationToken cancellationToken) =>
        Run(new CancelInterviewCommand(applicationId, interviewId), interviewId, cancellationToken);

    [HttpPost("job-applications/{applicationId:guid}/interviews/{interviewId:guid}/result")]
    [EndpointSummary("Record interview result / Ghi kết quả phỏng vấn")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> RecordInterviewResult(
        Guid applicationId,
        Guid interviewId,
        [FromBody] InterviewResultRequest request,
        CancellationToken cancellationToken) =>
        Run(new RecordInterviewResultCommand(applicationId, interviewId, request), interviewId, cancellationToken);

    [HttpPost("job-applications/{applicationId:guid}/rejection")]
    [EndpointSummary("Reject application / Từ chối hồ sơ")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> RejectApplication(
        Guid applicationId,
        [FromBody] RejectApplicationRequest request,
        CancellationToken cancellationToken) =>
        Run(new RejectJobApplicationCommand(applicationId, request), applicationId, cancellationToken);

    [HttpPost("job-applications/{applicationId:guid}/offer")]
    [EndpointSummary("Offer a job / Gửi lời mời nhận việc")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> OfferJob(
        Guid applicationId,
        [FromBody] JobOfferRequest request,
        CancellationToken cancellationToken) =>
        Run(new OfferJobCommand(applicationId, request), applicationId, cancellationToken);

    [HttpPost("job-applications/{applicationId:guid}/complete-hiring")]
    [EndpointSummary("Complete hiring / Hoàn tất tuyển dụng")]
    public Task<ActionResult<ApiResult<RecruitmentOperationResult>>> CompleteHiring(
        Guid applicationId,
        [FromBody] CompleteHiringRequest request,
        CancellationToken cancellationToken) =>
        Run(new CompleteJobHiringCommand(applicationId, request.LaborContractId),
            applicationId, cancellationToken);

    private Task<ActionResult<ApiResult<RecruitmentOperationResult>>> Run(
        IRequest<ServiceResult> command, Guid? resourceId, CancellationToken cancellationToken) =>
        Execute(command, (_, message) => new RecruitmentOperationResult(resourceId, message), cancellationToken);
}

public sealed record ApplyToJobRequest(string? CvFileId);

public sealed record InterviewDeclineRequest(string? Reason);

public sealed record RecruitmentOperationResult(Guid? ResourceId, string Message);
