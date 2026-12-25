using MediatR;
using Microsoft.AspNetCore.Mvc;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;
using TaskMind.ApplicationLayer.Features.Skills;
using TaskMind.ApplicationLayer.Features.Users;

namespace TaskMind.APIs.Controllers;

/// <summary>
///     Supports personal profiles, experience history and skill management.
/// <para>VI: Hỗ trợ hồ sơ cá nhân, lịch sử kinh nghiệm và quản lý kỹ năng.</para>
/// </summary>
public sealed class UsersController : ApiScaffoldControllerBase
{
    public UsersController(IMediator mediator) : base(mediator) { }

    /// <summary>
    ///     Returns the signed-in user's editable profile.
    /// <para>VI: Trả về hồ sơ có thể chỉnh sửa của người dùng đang đăng nhập.</para>
    /// </summary>
    [HttpGet("me/profile")]
    [EndpointSummary("Get my profile / Lấy hồ sơ của tôi")]
    public async Task<ActionResult<ApiResult<ProfileResult>>> GetMyProfile(CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
            return Unauthorized(new ApiResult<ProfileResult>(false, "unauthorized", "Không xác định được tài khoản hiện tại.", null));

        var result = await Mediator.Send(new GetCurrentAccountQuery(accountId), cancellationToken);
        return ExecuteProfile(result);
    }

    /// <summary>
    ///     Updates profile details used by the user and recruitment screens.
    /// <para>VI: Cập nhật thông tin hồ sơ dùng trong màn hình cá nhân và tuyển dụng.</para>
    /// </summary>
    [HttpPatch("me/profile")]
    [EndpointSummary("Update my profile / Cập nhật hồ sơ của tôi")]
    public async Task<ActionResult<ApiResult<ProfileResult>>> UpdateMyProfile(
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var names = request.DisplayName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        var firstName = names.FirstOrDefault();
        var lastName = names.Length > 1 ? names[1] : null;
        var result = await Mediator.Send(new UpdateCurrentProfileCommand(
            firstName, lastName, null, request.Biography, null, request.Phone,
            request.Location, null, null), cancellationToken);
        if (!result.IsSuccess)
            return StatusCode(GetStatusCode(result.Status),
                new ApiResult<ProfileResult>(false, result.Status.ToString().ToLowerInvariant(), result.Message, null));

        return await GetMyProfile(cancellationToken);
    }

    /// <summary>
    ///     Returns a public profile for reviews, recruitment and project-member details.
    /// <para>VI: Trả về hồ sơ công khai phục vụ đánh giá, tuyển dụng và xem thông tin thành
    ///     viên dự án.</para>
    /// </summary>
    [HttpGet("users/{userId:guid}/profile")]
    [EndpointSummary("Get public user profile / Lấy hồ sơ người dùng công khai")]
    public async Task<ActionResult<ApiResult<ProfileResult>>> GetPublicProfile(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetPublicUserProfileQuery(userId), cancellationToken);
        var response = new ApiResult<ProfileResult>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.IsSuccess && result.Data is not null
                ? new ProfileResult(
                    result.Data.UserId,
                    result.Data.FullName,
                    string.Empty,
                    string.Empty,
                    string.Empty,
                    result.Data.Bio,
                    string.Empty)
                : null);
        return StatusCode(GetStatusCode(result.Status), response);
    }

    /// <summary>
    ///     Lists the signed-in user's education and work experience.
    /// <para>VI: Liệt kê quá trình học tập và kinh nghiệm làm việc của người dùng hiện tại.</para>
    /// </summary>
    [HttpGet("me/experiences")]
    [EndpointSummary("List my experience / Liệt kê kinh nghiệm của tôi")]
    public async Task<ActionResult<ApiResult<PageResult<ExperienceResult>>>> ListExperiences(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await Mediator.Send(new ListPersonalExperiencesQuery(page, pageSize), cancellationToken);
        var response = new ApiResult<PageResult<ExperienceResult>>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.Data);
        return StatusCode(GetStatusCode(result.Status), response);
    }

    /// <summary>
    ///     Adds an education or work experience entry to the user's profile.
    /// <para>VI: Thêm một mục học vấn hoặc kinh nghiệm làm việc vào hồ sơ người dùng.</para>
    /// </summary>
    [HttpPost("me/experiences")]
    [EndpointSummary("Add experience / Thêm kinh nghiệm")]
    public async Task<ActionResult<ApiResult<ExperienceResult>>> AddExperience(
        [FromBody] ExperienceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new AddPersonalExperienceCommand(request), cancellationToken);
        var response = new ApiResult<ExperienceResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message, result.Data);
        return StatusCode(GetStatusCode(result.Status), response);
    }

    /// <summary>
    ///     Updates one experience entry without replacing the rest of the profile.
    /// <para>VI: Cập nhật một mục kinh nghiệm mà không thay thế các phần khác của hồ sơ.</para>
    /// </summary>
    [HttpPatch("me/experiences/{experienceId:guid}")]
    [EndpointSummary("Update experience / Cập nhật kinh nghiệm")]
    public async Task<ActionResult<ApiResult<ExperienceResult>>> UpdateExperience(
        Guid experienceId,
        [FromBody] ExperienceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new UpdatePersonalExperienceCommand(experienceId, request), cancellationToken);
        var response = new ApiResult<ExperienceResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message, result.Data);
        return StatusCode(GetStatusCode(result.Status), response);
    }

    /// <summary>
    ///     Removes an experience entry from the user's profile.
    /// <para>VI: Xóa một mục kinh nghiệm khỏi hồ sơ người dùng.</para>
    /// </summary>
    [HttpDelete("me/experiences/{experienceId:guid}")]
    [EndpointSummary("Delete experience / Xóa kinh nghiệm")]
    public async Task<ActionResult<ApiResult<OperationResult>>> DeleteExperience(
        Guid experienceId,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new DeletePersonalExperienceCommand(experienceId), cancellationToken);
        var response = new ApiResult<OperationResult>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.IsSuccess ? new OperationResult(experienceId, "success", result.Message) : null);
        return StatusCode(GetStatusCode(result.Status), response);
    }

    /// <summary>
    ///     Lists skills and levels associated with the signed-in user.
    /// <para>VI: Liệt kê kỹ năng và cấp độ tương ứng của người dùng hiện tại.</para>
    /// </summary>
    [HttpGet("me/skills")]
    [EndpointSummary("List my skills / Liệt kê kỹ năng của tôi")]
    public async Task<ActionResult<ApiResult<PageResult<SkillResult>>>> ListSkills(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await Mediator.Send(new GetMySkillsQuery(), cancellationToken);
        var items = result.Data?.Items.Select(item =>
            new SkillResult(item.SkillId, item.Name, item.Level, item.Category)).ToArray()
            ?? Array.Empty<SkillResult>();
        var response = new ApiResult<PageResult<SkillResult>>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.IsSuccess ? new PageResult<SkillResult>(items, page, pageSize, items.Length) : null);
        return StatusCode(GetStatusCode(result.Status), response);
    }

    /// <summary>
    ///     Adds a skill or submits a new skill proposal for review.
    /// <para>VI: Thêm kỹ năng hoặc gửi đề xuất kỹ năng mới để xét duyệt.</para>
    /// </summary>
    [HttpPost("me/skills")]
    [EndpointSummary("Add a skill / Thêm kỹ năng")]
    public async Task<ActionResult<ApiResult<SkillResult>>> AddSkill(
        [FromBody] SkillRequest request,
        CancellationToken cancellationToken)
    {
        if (request.SkillId is not null)
        {
            var result = await Mediator.Send(new AddMySkillCommand(request.SkillId.Value, request.Level), cancellationToken);
            if (!result.IsSuccess || result.Data is null)
                return StatusCode(GetStatusCode(result.Status),
                    new ApiResult<SkillResult>(false, result.Status.ToString().ToLowerInvariant(), result.Message, null));
            var data = result.Data;
            return StatusCode(StatusCodes.Status200OK,
                new ApiResult<SkillResult>(true, "success", result.Message,
                    new SkillResult(data.SkillId, data.Name, data.Level, data.Category)));
        }

        var proposal = await Mediator.Send(
            new ProposeSkillCommand(new TaskMind.ApplicationLayer.Features.Skills.SkillProposalRequest(request.Name, request.Evidence)),
            cancellationToken);
        return StatusCode(GetStatusCode(proposal.Status),
            new ApiResult<SkillResult>(proposal.IsSuccess, proposal.Status.ToString().ToLowerInvariant(), proposal.Message,
                proposal.IsSuccess ? new SkillResult(proposal.Data, request.Name, request.Level, request.Evidence) : null));
    }

    /// <summary>
    ///     Requests a skill-level assessment or links evidence to an existing skill.
    /// <para>VI: Yêu cầu đánh giá cấp độ kỹ năng hoặc liên kết minh chứng với
    ///     kỹ năng hiện có.</para>
    /// </summary>
    [HttpPost("me/skills/{skillId:guid}/assessment-requests")]
    [EndpointSummary("Request skill assessment / Yêu cầu đánh giá kỹ năng")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RequestSkillAssessment(
        Guid skillId,
        [FromBody] SkillAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new CreateSkillLevelUpRequestCommand(
            new SkillLevelUpRequestBody(skillId, "Assessment", null)), cancellationToken);
        var response = new ApiResult<OperationResult>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.IsSuccess ? new OperationResult(result.Data, "success", result.Message) : null);
        return StatusCode(GetStatusCode(result.Status), response);
    }

    /// <summary>
    ///     Lists skill progression and prior assessment outcomes for the current user.
    /// <para>VI: Liệt kê tiến trình kỹ năng và kết quả đánh giá trước đây của người dùng.</para>
    /// </summary>
    [HttpGet("me/skill-history")]
    [EndpointSummary("Get my skill history / Xem lịch sử kỹ năng")]
    public async Task<ActionResult<ApiResult<PageResult<SkillResult>>>> GetSkillHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await Mediator.Send(new GetMySkillHistoryQuery(page, pageSize), cancellationToken);
        var items = result.Data?.Items.Select(item =>
            new SkillResult(item.SkillId, item.SkillName ?? string.Empty,
                item.LevelAfter ?? item.LevelBefore ?? string.Empty, string.Empty)).ToArray()
            ?? Array.Empty<SkillResult>();
        var response = new ApiResult<PageResult<SkillResult>>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.IsSuccess && result.Data is not null
                ? new PageResult<SkillResult>(items, result.Data.Page, result.Data.PageSize, result.Data.TotalCount)
                : null);
        return StatusCode(GetStatusCode(result.Status), response);
    }

    /// <summary>
    ///     Lists notifications for the current account and supports the user notification
    ///     center.
    /// <para>VI: Liệt kê thông báo của tài khoản hiện tại để hiển thị trong trung tâm thông
    ///     báo.</para>
    /// </summary>
    [HttpGet("me/notifications")]
    [EndpointSummary("List my notifications / Liệt kê thông báo của tôi")]
    public async Task<ActionResult<ApiResult<PageResult<NotificationResult>>>> ListNotifications(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await Mediator.Send(new ListMyNotificationsQuery(null, page, pageSize), cancellationToken);
        var items = result.Data?.Items.Select(item =>
            new NotificationResult(item.Id, item.Title, item.Message, item.CreatedAtUtc, item.IsRead, null)).ToArray()
            ?? Array.Empty<NotificationResult>();
        var response = new ApiResult<PageResult<NotificationResult>>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.IsSuccess && result.Data is not null
                ? new PageResult<NotificationResult>(items, result.Data.Page, result.Data.PageSize, result.Data.TotalCount)
                : null);
        return StatusCode(GetStatusCode(result.Status), response);
    }

    /// <summary>
    ///     Marks one notification as read for the current account.
    /// <para>VI: Đánh dấu một thông báo đã đọc cho tài khoản hiện tại.</para>
    /// </summary>
    [HttpPost("me/notifications/{notificationId:guid}/read")]
    [EndpointSummary("Mark notification as read / Đánh dấu thông báo đã đọc")]
    public async Task<ActionResult<ApiResult<OperationResult>>> MarkNotificationRead(
        Guid notificationId,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new MarkMyNotificationReadCommand(notificationId), cancellationToken);
        var response = new ApiResult<OperationResult>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.IsSuccess ? new OperationResult(notificationId, "success", result.Message) : null);
        return StatusCode(GetStatusCode(result.Status), response);
    }

    /// <summary>
    ///     Marks every unread notification as read for the current account.
    /// <para>VI: Đánh dấu toàn bộ thông báo chưa đọc là đã đọc cho tài khoản hiện tại.</para>
    /// </summary>
    [HttpPost("me/notifications/read-all")]
    [EndpointSummary("Mark all notifications as read / Đánh dấu tất cả thông báo đã đọc")]
    public async Task<ActionResult<ApiResult<OperationResult>>> MarkAllNotificationsRead(
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new MarkAllMyNotificationsReadCommand(), cancellationToken);
        var response = new ApiResult<OperationResult>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.IsSuccess ? new OperationResult(null, "success", result.Message) : null);
        return StatusCode(GetStatusCode(result.Status), response);
    }

    /// <summary>
    ///     register a training institution from a user role
    /// </summary>
    [HttpPost("me/facility-registration")]
    [EndpointSummary("Register a training institution / Đăng ký cơ sở đào tạo")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RegisterTrainingInstitution(
        [FromBody] FacilityRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new RegisterTrainingInstitutionCommand(request), cancellationToken);
        var response = new ApiResult<OperationResult>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.IsSuccess ? new OperationResult(result.Data, "success", result.Message) : null);
        return StatusCode(GetStatusCode(result.Status), response);
    }
    private bool TryGetAccountId(out Guid accountId)
    {
        var claim = User.FindFirst("sub")?.Value
            ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out accountId);
    }

    private ActionResult<ApiResult<ProfileResult>> ExecuteProfile(ServiceResult<CurrentAccountDto> result)
    {
        var profile = result.Data;
        var response = new ApiResult<ProfileResult>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.IsSuccess && profile is not null
                ? new ProfileResult(
                    profile.AccountId,
                    profile.FullName,
                    profile.Email,
                    profile.PhoneNumber,
                    profile.Role,
                    profile.Bio,
                    profile.Address.City)
                : null);
        return StatusCode(GetStatusCode(result.Status), response);
    }
}
