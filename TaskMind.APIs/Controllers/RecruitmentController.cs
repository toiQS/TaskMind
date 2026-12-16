using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskMind.APIs.Controllers;

/// <summary>
///     Provides job discovery, recruitment moderation, applications and public reviews.
/// <para>VI: Cung cấp API tìm việc, kiểm duyệt tuyển dụng, ứng tuyển và đánh giá công khai.</para>
/// </summary>
public sealed class RecruitmentController : ApiScaffoldControllerBase
{
    /// <summary>
    ///     Lists open job postings for the user job-search screen.
    /// <para>VI: Liệt kê tin tuyển dụng đang mở cho màn hình tìm việc.</para>
    /// </summary>
    [HttpGet("job-postings")]
    [AllowAnonymous]
    [EndpointSummary("List open jobs / Liệt kê việc làm đang mở")]
    public ActionResult<ApiResult<PageResult<JobResult>>> ListOpenJobs(
        [FromQuery] string? search, [FromQuery] string? location,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        NotImplemented<PageResult<JobResult>>(nameof(ListOpenJobs));

    /// <summary>
    ///     Lists job postings managed by a company, including unpublished drafts.
    /// <para>VI: Liệt kê tin tuyển dụng do công ty quản lý, gồm cả bản nháp chưa đăng.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/job-postings")]
    [EndpointSummary("List company jobs / Liệt kê tin tuyển dụng công ty")]
    public ActionResult<ApiResult<PageResult<JobResult>>> ListCompanyJobs(
        Guid companyId, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        NotImplemented<PageResult<JobResult>>(nameof(ListCompanyJobs));

    /// <summary>
    ///     Creates a job posting draft with its position, schedule, compensation, description and requirements.
    /// <para>VI: Tạo bản nháp tuyển dụng gồm vị trí, lịch làm việc, đãi ngộ, mô tả và yêu cầu công việc.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/job-postings")]
    [EndpointSummary("Create job posting / Tạo tin tuyển dụng")]
    public ActionResult<ApiResult<JobResult>> CreateJob(Guid companyId, [FromBody] JobRequest request) =>
        NotImplemented<JobResult>(nameof(CreateJob));

    /// <summary>
    ///     Returns a job posting's complete details, requirements and application state.
    /// <para>VI: Trả về đầy đủ chi tiết, yêu cầu và trạng thái ứng tuyển của tin tuyển dụng.</para>
    /// </summary>
    [HttpGet("job-postings/{jobId:guid}")]
    [AllowAnonymous]
    [EndpointSummary("Get job posting / Lấy tin tuyển dụng")]
    public ActionResult<ApiResult<JobResult>> GetJob(Guid jobId) =>
        NotImplemented<JobResult>(nameof(GetJob));

    /// <summary>
    ///     Updates the complete content of a job posting.
    /// <para>VI: Cập nhật toàn bộ thông tin của tin tuyển dụng.</para>
    /// </summary>
    [HttpPatch("job-postings/{jobId:guid}")]
    [EndpointSummary("Update job posting / Cập nhật tin tuyển dụng")]
    public ActionResult<ApiResult<JobResult>> UpdateJob(Guid jobId, [FromBody] JobRequest request) =>
        NotImplemented<JobResult>(nameof(UpdateJob));

    /// <summary>
    ///     Publishes a draft job posting so candidates can discover and apply to it.
    /// <para>VI: Đăng tin tuyển dụng bản nháp để ứng viên có thể tìm thấy và ứng tuyển.</para>
    /// </summary>
    [HttpPost("job-postings/{jobId:guid}/publish")]
    [EndpointSummary("Publish job posting / Đăng tin tuyển dụng")]
    public ActionResult<ApiResult<OperationResult>> PublishJob(Guid jobId) =>
        NotImplemented<OperationResult>(nameof(PublishJob));

    /// <summary>
    ///     Closes a posting and prevents new applications.
    /// <para>VI: Đóng tin tuyển dụng và ngừng nhận đơn ứng tuyển mới.</para>
    /// </summary>
    [HttpPost("job-postings/{jobId:guid}/close")]
    [EndpointSummary("Close job posting / Đóng tin tuyển dụng")]
    public ActionResult<ApiResult<OperationResult>> CloseJob(Guid jobId) =>
        NotImplemented<OperationResult>(nameof(CloseJob));

    /// <summary>
    ///     Cancels a job posting owned by the company.
    /// <para>VI: Hủy tin tuyển dụng thuộc quyền quản lý của công ty.</para>
    /// </summary>
    [HttpPost("job-postings/{jobId:guid}/cancel")]
    [EndpointSummary("Cancel job posting / Hủy tin tuyển dụng")]
    public ActionResult<ApiResult<OperationResult>> CancelJob(Guid jobId, [FromBody] OrganizationDecisionRequest request) =>
        NotImplemented<OperationResult>(nameof(CancelJob));

    /// <summary>
    ///     Allows an administrator to cancel a posting after moderation.
    /// <para>VI: Cho phép quản trị viên hủy tin tuyển dụng sau khi kiểm duyệt.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/job-postings/{jobId:guid}/cancel")]
    [EndpointSummary("Moderate and cancel job posting / Kiểm duyệt và hủy tin tuyển dụng")]
    public ActionResult<ApiResult<OperationResult>> AdminCancelJob(Guid jobId, [FromBody] ModerationDecisionRequest request) =>
        NotImplemented<OperationResult>(nameof(AdminCancelJob));

    /// <summary>
    ///     Creates an application for the current user and selected job posting.
    /// <para>VI: Tạo đơn ứng tuyển của người dùng hiện tại cho tin tuyển dụng đã chọn.</para>
    /// </summary>
    [HttpPost("job-postings/{jobId:guid}/applications")]
    [EndpointSummary("Apply to job / Ứng tuyển việc làm")]
    public ActionResult<ApiResult<JobApplicationResult>> Apply(Guid jobId, [FromBody] JobApplicationRequest request) =>
        NotImplemented<JobApplicationResult>(nameof(Apply));

    /// <summary>
    ///     Lists job applications submitted by the current user.
    /// <para>VI: Liệt kê đơn ứng tuyển do người dùng hiện tại gửi.</para>
    /// </summary>
    [HttpGet("me/job-applications")]
    [EndpointSummary("List my job applications / Liệt kê đơn ứng tuyển của tôi")]
    public ActionResult<ApiResult<PageResult<JobApplicationResult>>> ListMyApplications(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        NotImplemented<PageResult<JobApplicationResult>>(nameof(ListMyApplications));

    /// <summary>
    ///     Lists candidates who applied to a specific job posting.
    /// <para>VI: Liệt kê ứng viên đã nộp đơn cho tin tuyển dụng cụ thể.</para>
    /// </summary>
    [HttpGet("job-postings/{jobId:guid}/applications")]
    [EndpointSummary("List job applicants / Liệt kê ứng viên")]
    public ActionResult<ApiResult<PageResult<JobApplicationResult>>> ListJobApplications(
        Guid jobId, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        NotImplemented<PageResult<JobApplicationResult>>(nameof(ListJobApplications));

    /// <summary>
    ///     Lists all applications received by a company's recruitment workspace.
    /// <para>VI: Liệt kê toàn bộ đơn ứng tuyển nhận được trong không gian tuyển dụng của công
    ///     ty.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/job-applications")]
    [EndpointSummary("List company applications / Liệt kê đơn ứng tuyển của công ty")]
    public ActionResult<ApiResult<PageResult<JobApplicationResult>>> ListCompanyApplications(
        Guid companyId, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        NotImplemented<PageResult<JobApplicationResult>>(nameof(ListCompanyApplications));

    /// <summary>
    ///     Moves an application through the recruitment pipeline and records a decision note.
    /// <para>VI: Chuyển đơn ứng tuyển sang bước tiếp theo trong quy trình và lưu ghi chú quyết
    ///     định.</para>
    /// </summary>
    [HttpPost("job-applications/{applicationId:guid}/status-transitions")]
    [EndpointSummary("Transition job application / Chuyển trạng thái đơn ứng tuyển")]
    public ActionResult<ApiResult<JobApplicationResult>> TransitionApplication(
        Guid applicationId, [FromBody] JobApplicationDecisionRequest request) =>
        NotImplemented<JobApplicationResult>(nameof(TransitionApplication));

    /// <summary>
    ///     Invites a successful applicant to join the company as staff.
    /// <para>VI: Mời ứng viên đạt yêu cầu tham gia công ty với tư cách nhân viên.</para>
    /// </summary>
    [HttpPost("job-applications/{applicationId:guid}/staff-invitations")]
    [EndpointSummary("Invite successful applicant / Mời ứng viên trúng tuyển")]
    public ActionResult<ApiResult<OperationResult>> InviteSuccessfulApplicant(
        Guid applicationId, [FromBody] OrganizationMemberRequest request) =>
        NotImplemented<OperationResult>(nameof(InviteSuccessfulApplicant));

    /// <summary>
    ///     Creates a review for a user, company or school after an interaction.
    /// <para>VI: Tạo đánh giá cho người dùng, công ty hoặc trường học sau khi tương tác.</para>
    /// </summary>
    [HttpPost("reviews")]
    [EndpointSummary("Create review / Tạo đánh giá")]
    public ActionResult<ApiResult<ReviewResult>> CreateReview([FromBody] ReviewRequest request) =>
        NotImplemented<ReviewResult>(nameof(CreateReview));

    /// <summary>
    ///     Lists public reviews written about a user.
    /// <para>VI: Liệt kê đánh giá công khai về người dùng.</para>
    /// </summary>
    [HttpGet("users/{userId:guid}/reviews")]
    [AllowAnonymous]
    [EndpointSummary("List user reviews / Liệt kê đánh giá người dùng")]
    public ActionResult<ApiResult<PageResult<ReviewResult>>> ListUserReviews(Guid userId) =>
        NotImplemented<PageResult<ReviewResult>>(nameof(ListUserReviews));

    /// <summary>
    ///     Lists public reviews written about a company.
    /// <para>VI: Liệt kê đánh giá công khai về công ty.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/reviews")]
    [AllowAnonymous]
    [EndpointSummary("List company reviews / Liệt kê đánh giá công ty")]
    public ActionResult<ApiResult<PageResult<ReviewResult>>> ListCompanyReviews(Guid companyId) =>
        NotImplemented<PageResult<ReviewResult>>(nameof(ListCompanyReviews));

    /// <summary>
    ///     Lists public reviews written about a school.
    /// <para>VI: Liệt kê đánh giá công khai về trường học.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/reviews")]
    [AllowAnonymous]
    [EndpointSummary("List school reviews / Liệt kê đánh giá trường học")]
    public ActionResult<ApiResult<PageResult<ReviewResult>>> ListSchoolReviews(Guid schoolId) =>
        NotImplemented<PageResult<ReviewResult>>(nameof(ListSchoolReviews));

    /// <summary>
    ///     Removes a review from public view after an administrator decision.
    /// <para>VI: Ẩn đánh giá khỏi chế độ công khai theo quyết định của quản trị viên.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/reviews/{reviewId:guid}/removal")]
    [EndpointSummary("Moderate review / Kiểm duyệt đánh giá")]
    public ActionResult<ApiResult<OperationResult>> RemoveReview(
        Guid reviewId, [FromBody] ModerationDecisionRequest request) =>
        NotImplemented<OperationResult>(nameof(RemoveReview));
}
