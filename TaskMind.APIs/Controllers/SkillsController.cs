using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskMind.APIs.Controllers;

/// <summary>
///     Supports skill discovery, skill-level requests, staff reflection and skill moderation.
/// <para>VI: Hỗ trợ tra cứu kỹ năng, yêu cầu nâng cấp cấp độ, đánh giá nhân viên và kiểm duyệt
///     kỹ năng.</para>
/// </summary>
public sealed class SkillsController : ApiScaffoldControllerBase
{
    public SkillsController(IMediator mediator) : base(mediator) { }

    /// <summary>
    ///     Lists approved skills available for profiles, assessments and recruitment filters.
    /// <para>VI: Liệt kê kỹ năng đã duyệt để dùng trong hồ sơ, bài đánh giá và bộ lọc tuyển
    ///     dụng.</para>
    /// </summary>
    [HttpGet("skills")]
    [AllowAnonymous]
    [EndpointSummary("List available skills / Liệt kê kỹ năng khả dụng")]
    public async Task<ActionResult<ApiResult<PageResult<SkillResult>>>> ListSkills(
        [FromQuery] string? search, [FromQuery] string? category,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default) =>
        await Execute(
            new GetSkillCatalogQuery(search, category, page, pageSize),
            result => new PageResult<SkillResult>(
                result.Items.Select(item => new SkillResult(item.Id, item.Name, "", item.Category)).ToArray(),
                result.Page, result.PageSize, result.TotalCount),
            cancellationToken);

    /// <summary>
    ///     Submits a proposed skill for administrator review.
    /// <para>VI: Gửi đề xuất kỹ năng để quản trị viên xem xét.</para>
    /// </summary>
    [HttpPost("skill-proposals")]
    [EndpointSummary("Propose a skill / Đề xuất kỹ năng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ProposeSkill(
        [FromBody] SkillProposalRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(
            new ProposeSkillCommand(request.Name, request.Category),
            cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<OperationResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new OperationResult(result.Data, "success", result.Message) : null));
    }

    /// <summary>
    ///     Lists skill proposals awaiting administrator moderation.
    /// <para>VI: Liệt kê đề xuất kỹ năng đang chờ quản trị viên kiểm duyệt.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpGet("admin/skill-proposals")]
    [EndpointSummary("List skill proposals / Liệt kê đề xuất kỹ năng")]
    public async Task<ActionResult<ApiResult<PageResult<SkillResult>>>> ListSkillProposals(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(
            new ListSkillProposalsQuery("pending", page, pageSize),
            result => new PageResult<SkillResult>(
                result.Items.Select(item => new SkillResult(item.Id, item.Name, item.Status, item.Category)).ToArray(),
                result.Page, result.PageSize, result.TotalCount),
            cancellationToken);

    /// <summary>
    ///     Approves a proposed skill and adds it to the public skill catalog.
    /// <para>VI: Phê duyệt kỹ năng được đề xuất và thêm vào danh mục công khai.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/skill-proposals/{proposalId:guid}/approve")]
    [EndpointSummary("Approve skill proposal / Phê duyệt đề xuất kỹ năng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ApproveSkillProposal(
        Guid proposalId,
        CancellationToken cancellationToken) =>
        await Execute(
            new DecideSkillProposalCommand(proposalId, true, null),
            (success, message) => new OperationResult(proposalId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Rejects a skill proposal and records the moderation reason.
    /// <para>VI: Từ chối đề xuất kỹ năng và lưu lý do kiểm duyệt.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/skill-proposals/{proposalId:guid}/reject")]
    [EndpointSummary("Reject skill proposal / Từ chối đề xuất kỹ năng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RejectSkillProposal(
        Guid proposalId, [FromBody] ModerationDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(
            new DecideSkillProposalCommand(proposalId, false, request.Reason),
            (success, message) => new OperationResult(proposalId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Creates an approved skill directly in the platform catalog.
    /// <para>VI: Tạo trực tiếp một kỹ năng đã được duyệt trong danh mục nền tảng.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/skills")]
    [EndpointSummary("Create approved skill / Tạo kỹ năng đã duyệt")]
    public async Task<ActionResult<ApiResult<SkillResult>>> CreateSkill(
        [FromBody] SkillProposalRequest request,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<SkillCategory>(request.Category, true, out var category) ||
            !Enum.IsDefined(category))
            return BadRequest(new ApiResult<SkillResult>(
                false, "failed", "Danh mục kỹ năng không hợp lệ.", null));

        var result = await Mediator.Send(new CreateAdminSkillCommand(
            request.Name, category), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<SkillResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess ? new SkillResult(result.Data, request.Name, "", category.ToString()) : null));
    }

    /// <summary>
    ///     Creates a skill-level review request with the supplied evidence.
    /// <para>VI: Tạo yêu cầu xem xét cấp độ kỹ năng kèm minh chứng được cung cấp.</para>
    /// </summary>
    [HttpPost("me/skill-level-requests")]
    [EndpointSummary("Request skill level review / Yêu cầu xét cấp độ kỹ năng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RequestSkillLevel(
        [FromBody] SkillAssessmentRequest request,
        CancellationToken cancellationToken) =>
        await Execute(
            new CreateSkillLevelUpRequestCommand(new SkillLevelUpRequestBody(
                request.SkillId, request.Description, request.AssessmentSubmissionId)),
            result => new OperationResult(result, "success", "Đã gửi yêu cầu xét cấp độ."),
            cancellationToken);

    /// <summary>
    ///     Lists the current user's pending and completed skill-level requests.
    /// <para>VI: Liệt kê yêu cầu xét cấp độ kỹ năng đang chờ hoặc đã hoàn tất
    ///     của người dùng.</para>
    /// </summary>
    [HttpGet("me/skill-level-requests")]
    [EndpointSummary("List my skill-level requests / Liệt kê yêu cầu cấp độ kỹ năng của tôi")]
    public async Task<ActionResult<ApiResult<PageResult<SkillLevelRequestResult>>>> ListMySkillLevelRequests(
        CancellationToken cancellationToken) =>
        await Execute(
            new ListMySkillLevelUpRequestsQuery(null, 1, 100),
            result => new PageResult<SkillLevelRequestResult>(
                result.Items.Select(item => new SkillLevelRequestResult(
                    item.Id, item.SkillId, item.SkillName, item.RequestedLevel, item.Status, item.DecisionNote)).ToArray(),
                result.Page, result.PageSize, result.TotalCount),
            cancellationToken);

    /// <summary>
    ///     Links a completed assessment submission to a skill-level request as evidence.
    /// <para>VI: Liên kết bài đánh giá đã hoàn tất làm minh chứng cho yêu cầu xét cấp độ kỹ
    ///     năng.</para>
    /// </summary>
    [HttpPost("me/skill-level-requests/{requestId:guid}/assessment-submissions")]
    [EndpointSummary("Attach assessment evidence / Đính kèm minh chứng đánh giá")]
    public async Task<ActionResult<ApiResult<OperationResult>>> AttachAssessmentEvidence(
        Guid requestId, [FromBody] AssessmentSubmissionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(
            new LinkSkillAssessmentSubmissionCommand(requestId, request.SubmissionId ?? Guid.Empty),
            (success, message) => new OperationResult(requestId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Approves a pending skill-level request and updates the user's verified level.
    /// <para>VI: Phê duyệt yêu cầu nâng cấp đang chờ và cập nhật cấp độ đã xác minh của người
    ///     dùng.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("skill-level-requests/{requestId:guid}/approve")]
    [EndpointSummary("Approve skill-level request / Phê duyệt yêu cầu cấp độ kỹ năng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ApproveSkillLevelRequest(
        Guid requestId,
        CancellationToken cancellationToken) =>
        await Execute(
            new DecideSkillLevelUpRequestCommand(requestId, true, null),
            (success, message) => new OperationResult(requestId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Rejects a skill-level request and returns a decision note.
    /// <para>VI: Từ chối yêu cầu cấp độ kỹ năng và trả về ghi chú quyết định.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("skill-level-requests/{requestId:guid}/reject")]
    [EndpointSummary("Reject skill-level request / Từ chối yêu cầu cấp độ kỹ năng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RejectSkillLevelRequest(
        Guid requestId, [FromBody] OrganizationDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(
            new DecideSkillLevelUpRequestCommand(requestId, false, request.Reason),
            (success, message) => new OperationResult(requestId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Creates a company request for a manager to review a staff member's skill evidence.
    /// <para>VI: Tạo yêu cầu công ty để quản lý đánh giá minh chứng kỹ năng của nhân viên.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/staff/{staffId:guid}/skill-reflection-requests")]
    [EndpointSummary("Request staff skill reflection / Yêu cầu đánh giá kỹ năng nhân viên")]
    public async Task<ActionResult<ApiResult<OperationResult>>> CreateSkillReflectionRequest(
        Guid companyId, Guid staffId, [FromBody] SkillReflectionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(
            new CreateSkillReflectionRequestCommand(companyId, staffId,
                new SkillReflectionRequestBody(request.SkillId, request.Evidence, request.Message)),
            result => new OperationResult(result, "success", "Đã tạo yêu cầu đánh giá kỹ năng."),
            cancellationToken);

    /// <summary>
    ///     Lists skill reflection requests for a company's staff workspace.
    /// <para>VI: Liệt kê yêu cầu đánh giá kỹ năng trong không gian nhân sự công ty.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/skill-reflection-requests")]
    [EndpointSummary("List company skill reflection requests / Liệt kê yêu cầu đánh giá kỹ năng")]
    public async Task<ActionResult<ApiResult<PageResult<SkillReflectionRequestResult>>>> ListSkillReflectionRequests(
        Guid companyId,
        CancellationToken cancellationToken) =>
        await Execute(
            new ListSkillReflectionRequestsQuery(companyId, null, 1, 100),
            result => new PageResult<SkillReflectionRequestResult>(
                result.Items.Select(item => new SkillReflectionRequestResult(
                    item.Id, item.StaffId, item.StaffName, item.SkillId,
                    item.SkillName, item.Status, item.DecisionNote)).ToArray(),
                result.Page, result.PageSize, result.TotalCount),
            cancellationToken);

    /// <summary>
    ///     Assigns an assessment paper to collect evidence for a staff skill reflection.
    /// <para>VI: Giao bài đánh giá để thu thập minh chứng cho yêu cầu đánh giá kỹ năng nhân
    ///     viên.</para>
    /// </summary>
    [HttpPost("skill-reflection-requests/{requestId:guid}/assessments")]
    [EndpointSummary("Assign reflection assessment / Giao bài đánh giá kỹ năng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> AssignReflectionAssessment(
        Guid requestId, [FromBody] SkillReflectionAssessmentRequest request,
        CancellationToken cancellationToken) =>
        await Execute(
            new AssignReflectionTestPaperCommand(requestId, request.TestPaperId),
            (success, message) => new OperationResult(requestId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Approves a skill reflection after reviewing its attached evidence.
    /// <para>VI: Phê duyệt đánh giá kỹ năng sau khi xem xét các minh chứng đính kèm.</para>
    /// </summary>
    [HttpPost("skill-reflection-requests/{requestId:guid}/approve")]
    [EndpointSummary("Approve skill reflection / Phê duyệt đánh giá kỹ năng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> ApproveSkillReflection(
        Guid requestId,
        CancellationToken cancellationToken) =>
        await Execute(
            new ReviewSkillReflectionRequestCommand(requestId, true, null),
            (success, message) => new OperationResult(requestId, success ? "success" : "failed", message),
            cancellationToken);

    /// <summary>
    ///     Dismisses a skill reflection request and records the reason.
    /// <para>VI: Bác bỏ yêu cầu đánh giá kỹ năng và lưu lý do.</para>
    /// </summary>
    [HttpPost("skill-reflection-requests/{requestId:guid}/dismiss")]
    [EndpointSummary("Dismiss skill reflection / Bác bỏ yêu cầu đánh giá kỹ năng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> DismissSkillReflection(
        Guid requestId, [FromBody] OrganizationDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(
            new ReviewSkillReflectionRequestCommand(requestId, false, request.Reason),
            (success, message) => new OperationResult(requestId, success ? "success" : "failed", message),
            cancellationToken);
}
