using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskMind.APIs.Controllers;

/// <summary>
///     Provides job discovery, recruitment moderation, applications and public reviews.
/// <para>VI: Cung cấp API tìm việc, kiểm duyệt tuyển dụng, ứng tuyển và đánh giá công khai.</para>
/// </summary>
public sealed class RecruitmentController : ApiScaffoldControllerBase
{
    public RecruitmentController(IMediator mediator) : base(mediator) { }

    /// <summary>
    ///     Lists open job postings for the user job-search screen.
    /// <para>VI: Liệt kê tin tuyển dụng đang mở cho màn hình tìm việc.</para>
    /// </summary>
    [HttpGet("job-postings")]
    [AllowAnonymous]
    [EndpointSummary("List open jobs / Liệt kê việc làm đang mở")]
    public async Task<ActionResult<ApiResult<PageResult<JobResult>>>> ListOpenJobs(
        [FromQuery] string? search, [FromQuery] string? location,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(
            new ListOpenJobPostingsQuery(page, pageSize, search, location),
            result => new PageResult<JobResult>(
                result.Items.Select(ToJobResult).ToArray(),
                result.Page,
                result.PageSize,
                result.TotalCount),
            cancellationToken);

    /// <summary>
    ///     Lists job postings managed by a company, including unpublished drafts.
    /// <para>VI: Liệt kê tin tuyển dụng do công ty quản lý, gồm cả bản nháp chưa đăng.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/job-postings")]
    [EndpointSummary("List company jobs / Liệt kê tin tuyển dụng công ty")]
    public async Task<ActionResult<ApiResult<PageResult<JobResult>>>> ListCompanyJobs(
        Guid companyId, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(
            new ListCompanyJobPostingsQuery(companyId, status, page, pageSize),
            result => new PageResult<JobResult>(
                result.Items.Select(ToJobResult).ToArray(),
                result.Page,
                result.PageSize,
                result.TotalCount),
            cancellationToken);

    /// <summary>
    ///     Creates a job posting draft with its position, schedule, compensation, description and requirements.
    /// <para>VI: Tạo bản nháp tuyển dụng gồm vị trí, lịch làm việc, đãi ngộ, mô tả và yêu cầu công việc.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/job-postings")]
    [EndpointSummary("Create job posting / Tạo tin tuyển dụng")]
    public async Task<ActionResult<ApiResult<JobResult>>> CreateJob(
        Guid companyId, [FromBody] JobRequest request, CancellationToken cancellationToken)
    {
        var created = await Mediator.Send(
            new CreateJobPostingCommand(companyId, ToJobPostingRequest(request)),
            cancellationToken);
        if (!created.IsSuccess)
            return StatusCode(GetStatusCode(created.Status),
                new ApiResult<JobResult>(false, created.Status.ToString().ToLowerInvariant(), created.Message, null));
        return await Execute(
            new GetJobPostingQuery(created.Data),
            ToJobResult,
            cancellationToken);
    }

    /// <summary>
    ///     Returns a job posting's complete details, requirements and application state.
    /// <para>VI: Trả về đầy đủ chi tiết, yêu cầu và trạng thái ứng tuyển của tin tuyển dụng.</para>
    /// </summary>
    [HttpGet("job-postings/{jobId:guid}")]
    [AllowAnonymous]
    [EndpointSummary("Get job posting / Lấy tin tuyển dụng")]
    public async Task<ActionResult<ApiResult<JobResult>>> GetJob(Guid jobId, CancellationToken cancellationToken) =>
        await Execute(new GetJobPostingQuery(jobId), ToJobResult, cancellationToken);

    /// <summary>
    ///     Updates the complete content of a job posting.
    /// <para>VI: Cập nhật toàn bộ thông tin của tin tuyển dụng.</para>
    /// </summary>
    [HttpPatch("job-postings/{jobId:guid}")]
    [EndpointSummary("Update job posting / Cập nhật tin tuyển dụng")]
    public async Task<ActionResult<ApiResult<JobResult>>> UpdateJob(
        Guid jobId, [FromBody] JobRequest request, CancellationToken cancellationToken)
    {
        var updated = await Mediator.Send(
            new UpdateJobPostingCommand(jobId, ToJobPostingRequest(request)),
            cancellationToken);
        if (!updated.IsSuccess)
            return StatusCode(GetStatusCode(updated.Status),
                new ApiResult<JobResult>(false, updated.Status.ToString().ToLowerInvariant(), updated.Message, null));
        return await Execute(new GetJobPostingQuery(jobId), ToJobResult, cancellationToken);
    }

    /// <summary>
    ///     Publishes a draft job posting so candidates can discover and apply to it.
    /// <para>VI: Đăng tin tuyển dụng bản nháp để ứng viên có thể tìm thấy và ứng tuyển.</para>
    /// </summary>
    [HttpPost("job-postings/{jobId:guid}/publish")]
    [EndpointSummary("Publish job posting / Đăng tin tuyển dụng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> PublishJob(Guid jobId, CancellationToken cancellationToken) =>
        await Execute(
            new PublishJobPostingCommand(jobId),
            (succeeded, message) => new OperationResult(jobId, succeeded ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Closes a posting and prevents new applications.
    /// <para>VI: Đóng tin tuyển dụng và ngừng nhận đơn ứng tuyển mới.</para>
    /// </summary>
    [HttpPost("job-postings/{jobId:guid}/close")]
    [EndpointSummary("Close job posting / Đóng tin tuyển dụng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> CloseJob(Guid jobId, CancellationToken cancellationToken) =>
        await Execute(
            new CloseJobPostingCommand(jobId),
            (succeeded, message) => new OperationResult(jobId, succeeded ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Cancels a job posting owned by the company.
    /// <para>VI: Hủy tin tuyển dụng thuộc quyền quản lý của công ty.</para>
    /// </summary>
    [HttpPost("job-postings/{jobId:guid}/cancel")]
    [EndpointSummary("Cancel job posting / Hủy tin tuyển dụng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> CancelJob(
        Guid jobId, [FromBody] OrganizationDecisionRequest request, CancellationToken cancellationToken) =>
        await Execute(
            new CancelJobPostingCommand(jobId, request.Reason, false),
            (succeeded, message) => new OperationResult(jobId, succeeded ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Allows an administrator to cancel a posting after moderation.
    /// <para>VI: Cho phép quản trị viên hủy tin tuyển dụng sau khi kiểm duyệt.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/job-postings/{jobId:guid}/cancel")]
    [EndpointSummary("Moderate and cancel job posting / Kiểm duyệt và hủy tin tuyển dụng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> AdminCancelJob(
        Guid jobId, [FromBody] ModerationDecisionRequest request, CancellationToken cancellationToken) =>
        await Execute(
            new CancelJobPostingCommand(jobId, request.Reason, true),
            (succeeded, message) => new OperationResult(jobId, succeeded ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Creates an application for the current user and selected job posting.
    /// <para>VI: Tạo đơn ứng tuyển của người dùng hiện tại cho tin tuyển dụng đã chọn.</para>
    /// </summary>
    [HttpPost("job-postings/{jobId:guid}/applications")]
    [EndpointSummary("Apply to job / Ứng tuyển việc làm")]
    public async Task<ActionResult<ApiResult<JobApplicationResult>>> Apply(
        Guid jobId, [FromBody] JobApplicationRequest request, CancellationToken cancellationToken) =>
        await Execute(
            new ApplyToJobCommand(jobId, request.ResumeReference, request.CoverLetter),
            application => new JobApplicationResult(
                application.Id,
                application.JobPostingId,
                application.ApplicantName,
                application.Status,
                new DateTimeOffset(application.AppliedAtUtc, TimeSpan.Zero)),
            cancellationToken);

    /// <summary>
    ///     Lists job applications submitted by the current user.
    /// <para>VI: Liệt kê đơn ứng tuyển do người dùng hiện tại gửi.</para>
    /// </summary>
    [HttpGet("me/job-applications")]
    [EndpointSummary("List my job applications / Liệt kê đơn ứng tuyển của tôi")]
    public async Task<ActionResult<ApiResult<PageResult<JobApplicationResult>>>> ListMyApplications(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(
            new ListMyJobApplicationsQuery(status, page, pageSize),
            result => new PageResult<JobApplicationResult>(
                result.Items.Select(item => new JobApplicationResult(
                    item.Id, item.JobPostingId, item.CompanyName, item.Status,
                    new DateTimeOffset(item.AppliedAtUtc, TimeSpan.Zero))).ToArray(),
                result.Page,
                result.PageSize,
                result.TotalCount),
            cancellationToken);

    /// <summary>
    ///     Lists candidates who applied to a specific job posting.
    /// <para>VI: Liệt kê ứng viên đã nộp đơn cho tin tuyển dụng cụ thể.</para>
    /// </summary>
    [HttpGet("job-postings/{jobId:guid}/applications")]
    [EndpointSummary("List job applicants / Liệt kê ứng viên")]
    public async Task<ActionResult<ApiResult<PageResult<JobApplicationResult>>>> ListJobApplications(
        Guid jobId, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(
            new ListJobApplicationsQuery(jobId, status, page, pageSize),
            result => new PageResult<JobApplicationResult>(
                result.Items.Select(ToJobApplicationResult).ToArray(),
                result.Page,
                result.PageSize,
                result.TotalCount),
            cancellationToken);

    /// <summary>
    ///     Lists all applications received by a company's recruitment workspace.
    /// <para>VI: Liệt kê toàn bộ đơn ứng tuyển nhận được trong không gian tuyển dụng của công
    ///     ty.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/job-applications")]
    [EndpointSummary("List company applications / Liệt kê đơn ứng tuyển của công ty")]
    public async Task<ActionResult<ApiResult<PageResult<JobApplicationResult>>>> ListCompanyApplications(
        Guid companyId, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(
            new ListCompanyJobApplicationsQuery(companyId, status, page, pageSize),
            result => new PageResult<JobApplicationResult>(
                result.Items.Select(item => new JobApplicationResult(
                    item.Id,
                    item.JobPostingId,
                    item.CandidateName,
                    item.Status,
                    new DateTimeOffset(item.AppliedAtUtc, TimeSpan.Zero))).ToArray(),
                result.Page,
                result.PageSize,
                result.TotalCount),
            cancellationToken);

    /// <summary>
    ///     Moves an application through the recruitment pipeline and records a decision note.
    /// <para>VI: Chuyển đơn ứng tuyển sang bước tiếp theo trong quy trình và lưu ghi chú quyết
    ///     định.</para>
    /// </summary>
    [HttpPost("job-applications/{applicationId:guid}/status-transitions")]
    [EndpointSummary("Transition job application / Chuyển trạng thái đơn ứng tuyển")]
    public async Task<ActionResult<ApiResult<JobApplicationResult>>> TransitionApplication(
        Guid applicationId, [FromBody] JobApplicationDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(
            new TransitionJobApplicationCommand(applicationId, request.Status),
            ToJobApplicationResult,
            cancellationToken);

    /// <summary>
    ///     Invites a successful applicant to join the company as staff.
    /// <para>VI: Mời ứng viên đạt yêu cầu tham gia công ty với tư cách nhân viên.</para>
    /// </summary>
    [HttpPost("job-applications/{applicationId:guid}/staff-invitations")]
    [EndpointSummary("Invite successful applicant / Mời ứng viên trúng tuyển")]
    public async Task<ActionResult<ApiResult<OperationResult>>> InviteSuccessfulApplicant(
        Guid applicationId, [FromBody] OrganizationMemberRequest request,
        CancellationToken cancellationToken) =>
        await Execute(
            new InviteSuccessfulApplicantCommand(applicationId),
            invitationId => new OperationResult(
                invitationId, "success", "Đã gửi lời mời nhân sự cho ứng viên."),
            cancellationToken);

    /// <summary>
    ///     Creates a review for a user, company or school after an interaction.
    /// <para>VI: Tạo đánh giá cho người dùng, công ty hoặc trường học sau khi tương tác.</para>
    /// </summary>
    [HttpPost("reviews")]
    [EndpointSummary("Create review / Tạo đánh giá")]
    public async Task<ActionResult<ApiResult<ReviewResult>>> CreateReview(
        [FromBody] ReviewRequest request, CancellationToken cancellationToken) =>
        await Execute(
            new CreateReviewCommand(new TaskMind.ApplicationLayer.Features.Recruitment.CreateReviewRequest(
                request.TargetType, request.SubjectId, request.Rating, request.Comment)),
            reviewId => new ReviewResult(
                reviewId, User.Identity?.Name ?? string.Empty, request.Rating,
                request.Comment, DateTimeOffset.UtcNow),
            cancellationToken);

    /// <summary>
    ///     Lists public reviews written about a user.
    /// <para>VI: Liệt kê đánh giá công khai về người dùng.</para>
    /// </summary>
    [HttpGet("users/{userId:guid}/reviews")]
    [AllowAnonymous]
    [EndpointSummary("List user reviews / Liệt kê đánh giá người dùng")]
    public async Task<ActionResult<ApiResult<PageResult<ReviewResult>>>> ListUserReviews(
        Guid userId, CancellationToken cancellationToken) =>
        await Execute(
            new ListReviewsQuery(ReviewTargetType.User, userId, 1, 100),
            ToReviewPage,
            cancellationToken);

    /// <summary>
    ///     Lists public reviews written about a company.
    /// <para>VI: Liệt kê đánh giá công khai về công ty.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/reviews")]
    [AllowAnonymous]
    [EndpointSummary("List company reviews / Liệt kê đánh giá công ty")]
    public async Task<ActionResult<ApiResult<PageResult<ReviewResult>>>> ListCompanyReviews(
        Guid companyId, CancellationToken cancellationToken) =>
        await Execute(
            new ListReviewsQuery(ReviewTargetType.Company, companyId, 1, 100),
            ToReviewPage,
            cancellationToken);

    /// <summary>
    ///     Lists public reviews written about a school.
    /// <para>VI: Liệt kê đánh giá công khai về trường học.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/reviews")]
    [AllowAnonymous]
    [EndpointSummary("List school reviews / Liệt kê đánh giá trường học")]
    public async Task<ActionResult<ApiResult<PageResult<ReviewResult>>>> ListSchoolReviews(
        Guid schoolId, CancellationToken cancellationToken) =>
        await Execute(
            new ListReviewsQuery(ReviewTargetType.School, schoolId, 1, 100),
            ToReviewPage,
            cancellationToken);

    /// <summary>
    ///     Removes a review from public view after an administrator decision.
    /// <para>VI: Ẩn đánh giá khỏi chế độ công khai theo quyết định của quản trị viên.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/reviews/{reviewId:guid}/removal")]
    [EndpointSummary("Moderate review / Kiểm duyệt đánh giá")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RemoveReview(
        Guid reviewId, [FromBody] ModerationDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(
            new RemoveReviewCommand(reviewId, request.Reason),
            (succeeded, message) => new OperationResult(reviewId, succeeded ? "success" : "failed", message),
            cancellationToken);

    private static JobPostingRequest ToJobPostingRequest(JobRequest request) =>
        new(request.Title, Array.Empty<Guid>(), request.Description, request.Location,
            request.EmploymentType, request.Position ?? string.Empty, request.WorkingTime ?? string.Empty,
            request.SalaryMin, request.SalaryMax, request.Benefits ?? string.Empty,
            request.Requirements ?? string.Empty);

    private static JobResult ToJobResult(JobPostingDto posting) =>
        new(posting.Id, posting.Title, posting.CompanyName, posting.Location,
            posting.EmploymentType, posting.Status, posting.Position, posting.WorkingTime,
            posting.SalaryMin, posting.SalaryMax, posting.Benefits, posting.Description,
            posting.Requirements);

    private static JobApplicationResult ToJobApplicationResult(JobApplicationItemDto application) =>
        new(application.Id, application.JobPostingId, application.ApplicantName, application.Status,
            new DateTimeOffset(application.AppliedAtUtc, TimeSpan.Zero));

    private static PageResult<ReviewResult> ToReviewPage(ReviewPageDto page) =>
        new(page.Items.Select(item => new ReviewResult(
            item.Id, item.ReviewerName, item.Rating, item.Comment,
            new DateTimeOffset(item.CreatedAtUtc, TimeSpan.Zero))).ToArray(),
            page.Page, page.PageSize, page.TotalCount);
}
