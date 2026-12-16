using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;

namespace TaskMind.APIs.Controllers;

/// <summary>
///     Provides test-paper authoring, assessment submissions, grading and certificate
///     verification.
/// <para>VI: Cung cấp API soạn bài kiểm tra, nộp bài, chấm điểm và xác minh chứng chỉ.</para>
/// </summary>
public sealed class AssessmentsController : ApiScaffoldControllerBase
{
    public AssessmentsController(IMediator mediator) : base(mediator) { }

    /// <summary>
    ///     Lists assessments currently available to the signed-in user.
    /// <para>VI: Liệt kê bài đánh giá hiện khả dụng cho người dùng đã đăng nhập.</para>
    /// </summary>
    [HttpGet("assessments/available")]
    [EndpointSummary("List available assessments / Liệt kê bài đánh giá khả dụng")]
    public ActionResult<ApiResult<PageResult<AssessmentResult>>> ListAvailable(
        [FromQuery] string? category, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        NotImplemented<PageResult<AssessmentResult>>(nameof(ListAvailable));

    /// <summary>
    ///     Lists assessments created or managed by the current teacher or organization.
    /// <para>VI: Liệt kê bài đánh giá do giáo viên hoặc tổ chức hiện tại tạo và quản lý.</para>
    /// </summary>
    [HttpGet("me/assessments")]
    [EndpointSummary("List managed assessments / Liệt kê bài đánh giá đang quản lý")]
    public ActionResult<ApiResult<PageResult<AssessmentResult>>> ListManaged(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        NotImplemented<PageResult<AssessmentResult>>(nameof(ListManaged));

    /// <summary>
    ///     Lists assessment papers across the platform for administrator review.
    /// <para>VI: Liệt kê bài kiểm tra trên toàn nền tảng để quản trị viên xem xét.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpGet("admin/assessments")]
    [EndpointSummary("List platform assessments / Liệt kê bài đánh giá toàn nền tảng")]
    public ActionResult<ApiResult<PageResult<AssessmentResult>>> ListPlatformAssessments(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        NotImplemented<PageResult<AssessmentResult>>(nameof(ListPlatformAssessments));

    /// <summary>
    ///     Creates a platform-wide assessment paper managed by an administrator.
    /// <para>VI: Tạo bài đánh giá toàn nền tảng do quản trị viên quản lý.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/assessments")]
    [EndpointSummary("Create platform assessment / Tạo bài đánh giá toàn nền tảng")]
    public ActionResult<ApiResult<AssessmentResult>> CreatePlatformAssessment([FromBody] AssessmentRequest request) =>
        NotImplemented<AssessmentResult>(nameof(CreatePlatformAssessment));

    /// <summary>
    ///     Lists assessment papers managed by a company for recruitment or staff skill
    ///     evaluation.
    /// <para>VI: Liệt kê bài đánh giá công ty dùng cho tuyển dụng hoặc đánh giá kỹ năng nhân
    ///     viên.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/assessments")]
    [EndpointSummary("List company assessments / Liệt kê bài đánh giá của công ty")]
    public ActionResult<ApiResult<PageResult<AssessmentResult>>> ListCompanyAssessments(Guid companyId) =>
        NotImplemented<PageResult<AssessmentResult>>(nameof(ListCompanyAssessments));

    /// <summary>
    ///     Lists assessment papers managed by a school for its courses and classes.
    /// <para>VI: Liệt kê bài đánh giá trường học quản lý cho các khóa và lớp học.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/assessments")]
    [EndpointSummary("List school assessments / Liệt kê bài đánh giá của trường")]
    public ActionResult<ApiResult<PageResult<AssessmentResult>>> ListSchoolAssessments(Guid schoolId) =>
        NotImplemented<PageResult<AssessmentResult>>(nameof(ListSchoolAssessments));

    /// <summary>
    ///     Creates an assessment paper for a company skill check.
    /// <para>VI: Tạo bài đánh giá kỹ năng cho công ty.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/assessments")]
    [EndpointSummary("Create company assessment / Tạo bài đánh giá công ty")]
    public ActionResult<ApiResult<AssessmentResult>> CreateCompanyAssessment(
        Guid companyId, [FromBody] AssessmentRequest request) =>
        NotImplemented<AssessmentResult>(nameof(CreateCompanyAssessment));

    /// <summary>
    ///     Creates an assessment paper for a school course or class.
    /// <para>VI: Tạo bài đánh giá cho khóa học hoặc lớp của trường.</para>
    /// </summary>
    [HttpPost("schools/{schoolId:guid}/assessments")]
    [EndpointSummary("Create school assessment / Tạo bài đánh giá trường học")]
    public ActionResult<ApiResult<AssessmentResult>> CreateSchoolAssessment(
        Guid schoolId, [FromBody] AssessmentRequest request) =>
        NotImplemented<AssessmentResult>(nameof(CreateSchoolAssessment));

    /// <summary>
    ///     Returns assessment instructions, questions and availability settings.
    /// <para>VI: Trả về hướng dẫn, câu hỏi và thiết lập khả dụng của bài đánh giá.</para>
    /// </summary>
    [HttpGet("assessments/{assessmentId:guid}")]
    [EndpointSummary("Get assessment / Lấy bài đánh giá")]
    public ActionResult<ApiResult<AssessmentResult>> GetAssessment(Guid assessmentId) =>
        NotImplemented<AssessmentResult>(nameof(GetAssessment));

    /// <summary>
    ///     Updates an assessment's instructions, category or due date.
    /// <para>VI: Cập nhật hướng dẫn, danh mục hoặc hạn hoàn thành bài đánh giá.</para>
    /// </summary>
    [HttpPatch("assessments/{assessmentId:guid}")]
    [EndpointSummary("Update assessment / Cập nhật bài đánh giá")]
    public ActionResult<ApiResult<AssessmentResult>> UpdateAssessment(
        Guid assessmentId, [FromBody] AssessmentRequest request) =>
        NotImplemented<AssessmentResult>(nameof(UpdateAssessment));

    /// <summary>
    ///     Adds a multiple-choice question and answer options to an assessment.
    /// <para>VI: Thêm câu hỏi trắc nghiệm và các lựa chọn trả lời vào bài đánh giá.</para>
    /// </summary>
    [HttpPost("assessments/{assessmentId:guid}/questions")]
    [EndpointSummary("Add assessment question / Thêm câu hỏi đánh giá")]
    public ActionResult<ApiResult<AssessmentQuestionResult>> AddQuestion(
        Guid assessmentId, [FromBody] AssessmentQuestionRequest request) =>
        NotImplemented<AssessmentQuestionResult>(nameof(AddQuestion));

    /// <summary>
    ///     Lists submissions made for an assessment for teacher review and grading.
    /// <para>VI: Liệt kê bài nộp để giáo viên xem xét và chấm điểm.</para>
    /// </summary>
    [HttpGet("assessments/{assessmentId:guid}/submissions")]
    [EndpointSummary("List assessment submissions / Liệt kê bài nộp đánh giá")]
    public ActionResult<ApiResult<PageResult<AssessmentSubmissionResult>>> ListSubmissions(
        Guid assessmentId, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        NotImplemented<PageResult<AssessmentSubmissionResult>>(nameof(ListSubmissions));

    /// <summary>
    ///     Creates a new submission for the current user's assessment attempt.
    /// <para>VI: Tạo bài làm mới cho lượt thực hiện bài đánh giá của người dùng hiện tại.</para>
    /// </summary>
    [HttpPost("assessments/{assessmentId:guid}/submissions")]
    [EndpointSummary("Start assessment submission / Bắt đầu làm bài đánh giá")]
    public ActionResult<ApiResult<AssessmentSubmissionResult>> CreateSubmission(Guid assessmentId) =>
        NotImplemented<AssessmentSubmissionResult>(nameof(CreateSubmission));

    /// <summary>
    ///     Saves or replaces answers while the assessment attempt is still open.
    /// <para>VI: Lưu hoặc thay thế câu trả lời khi lượt làm bài vẫn còn mở.</para>
    /// </summary>
    [HttpPut("assessment-submissions/{submissionId:guid}/answers")]
    [EndpointSummary("Save assessment answers / Lưu câu trả lời")]
    public ActionResult<ApiResult<AssessmentSubmissionResult>> SaveAnswers(
        Guid submissionId, [FromBody] AssessmentSubmissionRequest request) =>
        NotImplemented<AssessmentSubmissionResult>(nameof(SaveAnswers));

    /// <summary>
    ///     Lists assessment attempts belonging to the signed-in user.
    /// <para>VI: Liệt kê các lượt làm bài của người dùng đang đăng nhập.</para>
    /// </summary>
    [HttpGet("me/assessment-submissions")]
    [EndpointSummary("List my assessment submissions / Liệt kê bài nộp của tôi")]
    public ActionResult<ApiResult<PageResult<AssessmentSubmissionResult>>> ListMySubmissions(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        NotImplemented<PageResult<AssessmentSubmissionResult>>(nameof(ListMySubmissions));

    /// <summary>
    ///     Returns one submission's answers, state and any available score.
    /// <para>VI: Trả về câu trả lời, trạng thái và điểm số hiện có của một bài nộp.</para>
    /// </summary>
    [HttpGet("assessment-submissions/{submissionId:guid}")]
    [EndpointSummary("Get assessment submission / Lấy bài nộp đánh giá")]
    public ActionResult<ApiResult<AssessmentSubmissionResult>> GetSubmission(Guid submissionId) =>
        NotImplemented<AssessmentSubmissionResult>(nameof(GetSubmission));

    /// <summary>
    ///     Finalizes an attempt so it can no longer be edited and enters it into grading.
    /// <para>VI: Hoàn tất lượt làm bài để khóa chỉnh sửa và chuyển sang chấm điểm.</para>
    /// </summary>
    [HttpPost("assessment-submissions/{submissionId:guid}/submit")]
    [EndpointSummary("Submit assessment / Nộp bài đánh giá")]
    public ActionResult<ApiResult<AssessmentSubmissionResult>> SubmitSubmission(Guid submissionId) =>
        NotImplemented<AssessmentSubmissionResult>(nameof(SubmitSubmission));

    /// <summary>
    ///     Records a teacher's score and feedback for a submitted assessment.
    /// <para>VI: Ghi nhận điểm số và phản hồi của giáo viên cho bài đánh giá đã nộp.</para>
    /// </summary>
    [HttpPost("assessment-submissions/{submissionId:guid}/grades")]
    [EndpointSummary("Grade assessment submission / Chấm bài đánh giá")]
    public ActionResult<ApiResult<AssessmentSubmissionResult>> GradeSubmission(
        Guid submissionId, [FromBody] GradeAssessmentRequest request) =>
        NotImplemented<AssessmentSubmissionResult>(nameof(GradeSubmission));

    /// <summary>
    ///     Lists certificates issued to the current user.
    /// <para>VI: Liệt kê chứng chỉ đã cấp cho người dùng hiện tại.</para>
    /// </summary>
    [HttpGet("me/certificates")]
    [EndpointSummary("List my certificates / Liệt kê chứng chỉ của tôi")]
    public ActionResult<ApiResult<PageResult<CertificateResult>>> ListCertificates() =>
        NotImplemented<PageResult<CertificateResult>>(nameof(ListCertificates));

    /// <summary>
    ///     Verifies a certificate code and returns its validity and issuer details.
    /// <para>VI: Xác minh mã chứng chỉ và trả về hiệu lực cùng thông tin đơn vị cấp.</para>
    /// </summary>
    [HttpGet("certificates/{verificationCode}/verification")]
    [AllowAnonymous]
    [EndpointSummary("Verify certificate / Xác minh chứng chỉ")]
    public ActionResult<ApiResult<CertificateResult>> VerifyCertificate(string verificationCode) =>
        NotImplemented<CertificateResult>(nameof(VerifyCertificate));
}
