using Microsoft.AspNetCore.Mvc;
using MediatR;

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
    public ActionResult<ApiResult<ProfileResult>> GetMyProfile() =>
        NotImplemented<ProfileResult>(nameof(GetMyProfile));

    /// <summary>
    ///     Updates profile details used by the user and recruitment screens.
    /// <para>VI: Cập nhật thông tin hồ sơ dùng trong màn hình cá nhân và tuyển dụng.</para>
    /// </summary>
    [HttpPatch("me/profile")]
    [EndpointSummary("Update my profile / Cập nhật hồ sơ của tôi")]
    public ActionResult<ApiResult<ProfileResult>> UpdateMyProfile([FromBody] UpdateProfileRequest request) =>
        NotImplemented<ProfileResult>(nameof(UpdateMyProfile));

    /// <summary>
    ///     Returns a public profile for reviews, recruitment and project-member details.
    /// <para>VI: Trả về hồ sơ công khai phục vụ đánh giá, tuyển dụng và xem thông tin thành
    ///     viên dự án.</para>
    /// </summary>
    [HttpGet("users/{userId:guid}/profile")]
    [EndpointSummary("Get public user profile / Lấy hồ sơ người dùng công khai")]
    public ActionResult<ApiResult<ProfileResult>> GetPublicProfile(Guid userId) =>
        NotImplemented<ProfileResult>(nameof(GetPublicProfile));

    /// <summary>
    ///     Lists the signed-in user's education and work experience.
    /// <para>VI: Liệt kê quá trình học tập và kinh nghiệm làm việc của người dùng hiện tại.</para>
    /// </summary>
    [HttpGet("me/experiences")]
    [EndpointSummary("List my experience / Liệt kê kinh nghiệm của tôi")]
    public ActionResult<ApiResult<PageResult<ExperienceResult>>> ListExperiences(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        NotImplemented<PageResult<ExperienceResult>>(nameof(ListExperiences));

    /// <summary>
    ///     Adds an education or work experience entry to the user's profile.
    /// <para>VI: Thêm một mục học vấn hoặc kinh nghiệm làm việc vào hồ sơ người dùng.</para>
    /// </summary>
    [HttpPost("me/experiences")]
    [EndpointSummary("Add experience / Thêm kinh nghiệm")]
    public ActionResult<ApiResult<ExperienceResult>> AddExperience([FromBody] ExperienceRequest request) =>
        NotImplemented<ExperienceResult>(nameof(AddExperience));

    /// <summary>
    ///     Updates one experience entry without replacing the rest of the profile.
    /// <para>VI: Cập nhật một mục kinh nghiệm mà không thay thế các phần khác của hồ sơ.</para>
    /// </summary>
    [HttpPatch("me/experiences/{experienceId:guid}")]
    [EndpointSummary("Update experience / Cập nhật kinh nghiệm")]
    public ActionResult<ApiResult<ExperienceResult>> UpdateExperience(Guid experienceId, [FromBody] ExperienceRequest request) =>
        NotImplemented<ExperienceResult>(nameof(UpdateExperience));

    /// <summary>
    ///     Removes an experience entry from the user's profile.
    /// <para>VI: Xóa một mục kinh nghiệm khỏi hồ sơ người dùng.</para>
    /// </summary>
    [HttpDelete("me/experiences/{experienceId:guid}")]
    [EndpointSummary("Delete experience / Xóa kinh nghiệm")]
    public ActionResult<ApiResult<OperationResult>> DeleteExperience(Guid experienceId) =>
        NotImplemented<OperationResult>(nameof(DeleteExperience));

    /// <summary>
    ///     Lists skills and levels associated with the signed-in user.
    /// <para>VI: Liệt kê kỹ năng và cấp độ tương ứng của người dùng hiện tại.</para>
    /// </summary>
    [HttpGet("me/skills")]
    [EndpointSummary("List my skills / Liệt kê kỹ năng của tôi")]
    public ActionResult<ApiResult<PageResult<SkillResult>>> ListSkills(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50) =>
        NotImplemented<PageResult<SkillResult>>(nameof(ListSkills));

    /// <summary>
    ///     Adds a skill or submits a new skill proposal for review.
    /// <para>VI: Thêm kỹ năng hoặc gửi đề xuất kỹ năng mới để xét duyệt.</para>
    /// </summary>
    [HttpPost("me/skills")]
    [EndpointSummary("Add a skill / Thêm kỹ năng")]
    public ActionResult<ApiResult<SkillResult>> AddSkill([FromBody] SkillRequest request) =>
        NotImplemented<SkillResult>(nameof(AddSkill));

    /// <summary>
    ///     Requests a skill-level assessment or links evidence to an existing skill.
    /// <para>VI: Yêu cầu đánh giá cấp độ kỹ năng hoặc liên kết minh chứng với
    ///     kỹ năng hiện có.</para>
    /// </summary>
    [HttpPost("me/skills/{skillId:guid}/assessment-requests")]
    [EndpointSummary("Request skill assessment / Yêu cầu đánh giá kỹ năng")]
    public ActionResult<ApiResult<OperationResult>> RequestSkillAssessment(Guid skillId, [FromBody] SkillAssessmentRequest request) =>
        NotImplemented<OperationResult>(nameof(RequestSkillAssessment));

    /// <summary>
    ///     Lists skill progression and prior assessment outcomes for the current user.
    /// <para>VI: Liệt kê tiến trình kỹ năng và kết quả đánh giá trước đây của người dùng.</para>
    /// </summary>
    [HttpGet("me/skill-history")]
    [EndpointSummary("Get my skill history / Xem lịch sử kỹ năng")]
    public ActionResult<ApiResult<PageResult<SkillResult>>> GetSkillHistory(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50) =>
        NotImplemented<PageResult<SkillResult>>(nameof(GetSkillHistory));

    /// <summary>
    ///     Lists notifications for the current account and supports the user notification
    ///     center.
    /// <para>VI: Liệt kê thông báo của tài khoản hiện tại để hiển thị trong trung tâm thông
    ///     báo.</para>
    /// </summary>
    [HttpGet("me/notifications")]
    [EndpointSummary("List my notifications / Liệt kê thông báo của tôi")]
    public ActionResult<ApiResult<PageResult<NotificationResult>>> ListNotifications(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        NotImplemented<PageResult<NotificationResult>>(nameof(ListNotifications));

    /// <summary>
    ///     Marks one notification as read for the current account.
    /// <para>VI: Đánh dấu một thông báo đã đọc cho tài khoản hiện tại.</para>
    /// </summary>
    [HttpPost("me/notifications/{notificationId:guid}/read")]
    [EndpointSummary("Mark notification as read / Đánh dấu thông báo đã đọc")]
    public ActionResult<ApiResult<OperationResult>> MarkNotificationRead(Guid notificationId) =>
        NotImplemented<OperationResult>(nameof(MarkNotificationRead));

    /// <summary>
    ///     Marks every unread notification as read for the current account.
    /// <para>VI: Đánh dấu toàn bộ thông báo chưa đọc là đã đọc cho tài khoản hiện tại.</para>
    /// </summary>
    [HttpPost("me/notifications/read-all")]
    [EndpointSummary("Mark all notifications as read / Đánh dấu tất cả thông báo đã đọc")]
    public ActionResult<ApiResult<OperationResult>> MarkAllNotificationsRead() =>
        NotImplemented<OperationResult>(nameof(MarkAllNotificationsRead));
}
