using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using TaskMind.ApplicationLayer.Features.Assessments;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.ApplicationLayer.Features.Auths;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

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
    public Task<ActionResult<ApiResult<PageResult<AssessmentResult>>>> ListAvailable(
        [FromQuery] string? category, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListAvailableTestPapersQuery(page, pageSize, category),
            result => new PageResult<AssessmentResult>(
                result.Items.Select(item => new AssessmentResult(item.Id, item.Title, item.Category,
                    item.QuestionCount, item.DueAtUtc, item.Status, item.Description)).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Lists assessments created or managed by the current teacher or organization.
    /// <para>VI: Liệt kê bài đánh giá do giáo viên hoặc tổ chức hiện tại tạo và quản lý.</para>
    /// </summary>
    [HttpGet("me/assessments")]
    [EndpointSummary("List managed assessments / Liệt kê bài đánh giá đang quản lý")]
    public Task<ActionResult<ApiResult<PageResult<AssessmentResult>>>> ListManaged(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListManagedTestPapersQuery(page, pageSize),
            result => new PageResult<AssessmentResult>(
                result.Items.Select(item => new AssessmentResult(item.Id, item.Title, item.Category,
                    item.QuestionCount, item.DueAtUtc, item.Status, item.Description)).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Lists assessment papers across the platform for administrator review.
    /// <para>VI: Liệt kê bài kiểm tra trên toàn nền tảng để quản trị viên xem xét.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpGet("admin/assessments")]
    [EndpointSummary("List platform assessments / Liệt kê bài đánh giá toàn nền tảng")]
    public Task<ActionResult<ApiResult<PageResult<AssessmentResult>>>> ListPlatformAssessments(
        [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListPlatformTestPapersQuery(status, page, pageSize),
            result => new PageResult<AssessmentResult>(
                result.Items.Select(item => new AssessmentResult(item.Id, item.Title, item.Category,
                    item.QuestionCount, item.DueAtUtc, item.Status, item.Description)).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Creates a platform-wide assessment paper managed by an administrator.
    /// <para>VI: Tạo bài đánh giá toàn nền tảng do quản trị viên quản lý.</para>
    /// </summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/assessments")]
    [EndpointSummary("Create platform assessment / Tạo bài đánh giá toàn nền tảng")]
    public Task<ActionResult<ApiResult<AssessmentResult>>> CreatePlatformAssessment(
        [FromBody] AssessmentRequest request, CancellationToken cancellationToken) =>
        Execute(new CreateTestPaperCommand(TestOwnerType.Platform, Guid.Empty,
                request.Title, 60, request.Description, request.Category, request.DueAt),
            paper => new AssessmentResult(paper.Id, paper.Title, paper.Category,
                paper.QuestionCount, paper.DueAtUtc, paper.Status, paper.Description), cancellationToken);

    /// <summary>
    ///     Lists assessment papers managed by a company for recruitment or staff skill
    ///     evaluation.
    /// <para>VI: Liệt kê bài đánh giá công ty dùng cho tuyển dụng hoặc đánh giá kỹ năng nhân
    ///     viên.</para>
    /// </summary>
    [HttpGet("companies/{companyId:guid}/assessments")]
    [EndpointSummary("List company assessments / Liệt kê bài đánh giá của công ty")]
    public Task<ActionResult<ApiResult<PageResult<AssessmentResult>>>> ListCompanyAssessments(
        Guid companyId,
        CancellationToken cancellationToken) =>
        Execute(new ListTestPapersQuery(TestOwnerType.Company, companyId),
            result => new PageResult<AssessmentResult>(
                result.Items.Select(item => new AssessmentResult(item.Id, item.Title, item.Category,
                    item.QuestionCount, item.DueAtUtc, item.Status, item.Description)).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Lists assessment papers managed by a school for its courses and classes.
    /// <para>VI: Liệt kê bài đánh giá trường học quản lý cho các khóa và lớp học.</para>
    /// </summary>
    [HttpGet("schools/{schoolId:guid}/assessments")]
    [EndpointSummary("List school assessments / Liệt kê bài đánh giá của trường")]
    public Task<ActionResult<ApiResult<PageResult<AssessmentResult>>>> ListSchoolAssessments(
        Guid schoolId,
        CancellationToken cancellationToken) =>
        Execute(new ListTestPapersQuery(TestOwnerType.School, schoolId),
            result => new PageResult<AssessmentResult>(
                result.Items.Select(item => new AssessmentResult(item.Id, item.Title, item.Category,
                    item.QuestionCount, item.DueAtUtc, item.Status, item.Description)).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Creates an assessment paper for a company skill check.
    /// <para>VI: Tạo bài đánh giá kỹ năng cho công ty.</para>
    /// </summary>
    [HttpPost("companies/{companyId:guid}/assessments")]
    [EndpointSummary("Create company assessment / Tạo bài đánh giá công ty")]
    public Task<ActionResult<ApiResult<AssessmentResult>>> CreateCompanyAssessment(
        Guid companyId, [FromBody] AssessmentRequest request,
        CancellationToken cancellationToken) =>
        Execute(new CreateTestPaperCommand(TestOwnerType.Company, companyId, request.Title, 60,
                request.Description, request.Category, request.DueAt),
            paper => new AssessmentResult(paper.Id, paper.Title, paper.Category,
                paper.QuestionCount, paper.DueAtUtc, paper.Status, paper.Description), cancellationToken);

    /// <summary>
    ///     Creates an assessment paper for a school course or class.
    /// <para>VI: Tạo bài đánh giá cho khóa học hoặc lớp của trường.</para>
    /// </summary>
    [HttpPost("schools/{schoolId:guid}/assessments")]
    [EndpointSummary("Create school assessment / Tạo bài đánh giá trường học")]
    public Task<ActionResult<ApiResult<AssessmentResult>>> CreateSchoolAssessment(
        Guid schoolId, [FromBody] AssessmentRequest request,
        CancellationToken cancellationToken) =>
        Execute(new CreateTestPaperCommand(TestOwnerType.School, schoolId, request.Title, 60,
                request.Description, request.Category, request.DueAt),
            paper => new AssessmentResult(paper.Id, paper.Title, paper.Category,
                paper.QuestionCount, paper.DueAtUtc, paper.Status, paper.Description), cancellationToken);

    /// <summary>
    ///     Returns assessment instructions, questions and availability settings.
    /// <para>VI: Trả về hướng dẫn, câu hỏi và thiết lập khả dụng của bài đánh giá.</para>
    /// </summary>
    [HttpGet("assessments/{assessmentId:guid}")]
    [EndpointSummary("Get assessment / Lấy bài đánh giá")]
    public Task<ActionResult<ApiResult<AssessmentResult>>> GetAssessment(
        Guid assessmentId,
        CancellationToken cancellationToken) =>
        Execute(new GetTestPaperQuery(assessmentId),
            paper => new AssessmentResult(paper.Id, paper.Title, paper.Category,
                paper.QuestionCount, paper.DueAtUtc, paper.Status, paper.Description), cancellationToken);

    /// <summary>
    ///     Updates an assessment's instructions, category or due date.
    /// <para>VI: Cập nhật hướng dẫn, danh mục hoặc hạn hoàn thành bài đánh giá.</para>
    /// </summary>
    [HttpPatch("assessments/{assessmentId:guid}")]
    [EndpointSummary("Update assessment / Cập nhật bài đánh giá")]
    public Task<ActionResult<ApiResult<AssessmentResult>>> UpdateAssessment(
        Guid assessmentId, [FromBody] AssessmentRequest request,
        CancellationToken cancellationToken) =>
        Execute(new UpdateTestPaperCommand(assessmentId, request.Title, 60,
                request.Description, request.Category, request.DueAt),
            paper => new AssessmentResult(paper.Id, paper.Title, paper.Category,
                paper.QuestionCount, paper.DueAtUtc, paper.Status, paper.Description), cancellationToken);

    /// <summary>
    ///     Adds a multiple-choice question and answer options to an assessment.
    /// <para>VI: Thêm câu hỏi trắc nghiệm và các lựa chọn trả lời vào bài đánh giá.</para>
    /// </summary>
    [HttpPost("assessments/{assessmentId:guid}/questions")]
    [EndpointSummary("Add assessment question / Thêm câu hỏi đánh giá")]
    public Task<ActionResult<ApiResult<AssessmentQuestionResult>>> AddQuestion(
        Guid assessmentId, [FromBody] AssessmentQuestionRequest request,
        CancellationToken cancellationToken) =>
        Execute(new AddTestQuestionCommand(assessmentId, request.Prompt, request.Options,
            request.CorrectOptionIndex, request.Points),
            question => new AssessmentQuestionResult(question.Id, question.Prompt,
                question.Options.ToArray(), 1), cancellationToken);

    /// <summary>
    ///     Lists submissions made for an assessment for teacher review and grading.
    /// <para>VI: Liệt kê bài nộp để giáo viên xem xét và chấm điểm.</para>
    /// </summary>
    [HttpGet("assessments/{assessmentId:guid}/submissions")]
    [EndpointSummary("List assessment submissions / Liệt kê bài nộp đánh giá")]
    public Task<ActionResult<ApiResult<PageResult<AssessmentSubmissionResult>>>> ListSubmissions(
        Guid assessmentId, [FromQuery] string? status, [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default) =>
        Execute(new ListTestPaperSubmissionsQuery(assessmentId, status, page, pageSize),
            result => new PageResult<AssessmentSubmissionResult>(
                result.Items.Select(item => new AssessmentSubmissionResult(item.Id, assessmentId,
                    item.Status, item.Score,
                    item.SubmittedAtUtc.HasValue
                        ? new DateTimeOffset(DateTime.SpecifyKind(item.SubmittedAtUtc.Value, DateTimeKind.Utc))
                        : null)).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Creates a new submission for the current user's assessment attempt.
    /// <para>VI: Tạo bài làm mới cho lượt thực hiện bài đánh giá của người dùng hiện tại.</para>
    /// </summary>
    [HttpPost("assessments/{assessmentId:guid}/submissions")]
    [EndpointSummary("Start assessment submission / Bắt đầu làm bài đánh giá")]
    public async Task<ActionResult<ApiResult<AssessmentSubmissionResult>>> CreateSubmission(
        Guid assessmentId,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new CreateSubmissionCommand(assessmentId), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<AssessmentSubmissionResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess && result.Data is not null
                ? new AssessmentSubmissionResult(result.Data.Id, assessmentId, "Draft", null, null)
                : null));
    }

    /// <summary>
    ///     Saves or replaces answers while the assessment attempt is still open.
    /// <para>VI: Lưu hoặc thay thế câu trả lời khi lượt làm bài vẫn còn mở.</para>
    /// </summary>
    [HttpPut("assessment-submissions/{submissionId:guid}/answers")]
    [EndpointSummary("Save assessment answers / Lưu câu trả lời")]
    public async Task<ActionResult<ApiResult<AssessmentSubmissionResult>>> SaveAnswers(
        Guid submissionId, [FromBody] AssessmentSubmissionRequest request,
        CancellationToken cancellationToken)
    {
        var answers = request.Answers.Select(answer =>
            int.TryParse(answer.Answer, out var selectedIndex)
                ? new SubmissionAnswerInput(answer.QuestionId, selectedIndex)
                : new SubmissionAnswerInput(answer.QuestionId, -1)).ToArray();
        var result = await Mediator.Send(new SaveSubmissionAnswersCommand(submissionId, answers), cancellationToken);
        if (!result.IsSuccess)
            return StatusCode(GetStatusCode(result.Status), new ApiResult<AssessmentSubmissionResult>(
                false, result.Status.ToString().ToLowerInvariant(), result.Message, null));
        return await GetSubmission(submissionId, cancellationToken);
    }

    /// <summary>
    ///     Lists assessment attempts belonging to the signed-in user.
    /// <para>VI: Liệt kê các lượt làm bài của người dùng đang đăng nhập.</para>
    /// </summary>
    [HttpGet("me/assessment-submissions")]
    [EndpointSummary("List my assessment submissions / Liệt kê bài nộp của tôi")]
    public Task<ActionResult<ApiResult<PageResult<AssessmentSubmissionResult>>>> ListMySubmissions(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListMySubmissionsQuery(null, page, pageSize),
            result => new PageResult<AssessmentSubmissionResult>(
                result.Items.Select(item => new AssessmentSubmissionResult(item.Id, item.TestPaperId,
                    item.Status, item.Score,
                    item.SubmittedAtUtc.HasValue ? new DateTimeOffset(item.SubmittedAtUtc.Value) : null)).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Returns one submission's answers, state and any available score.
    /// <para>VI: Trả về câu trả lời, trạng thái và điểm số hiện có của một bài nộp.</para>
    /// </summary>
    [HttpGet("assessment-submissions/{submissionId:guid}")]
    [EndpointSummary("Get assessment submission / Lấy bài nộp đánh giá")]
    public Task<ActionResult<ApiResult<AssessmentSubmissionResult>>> GetSubmission(
        Guid submissionId,
        CancellationToken cancellationToken) =>
        Execute(new GetSubmissionQuery(submissionId),
            submission => new AssessmentSubmissionResult(submission.Id, submission.TestPaperId,
                submission.IsGraded ? "Graded" : submission.SubmittedAtUtc.HasValue ? "Submitted" : "Draft",
                submission.Score,
                submission.SubmittedAtUtc.HasValue ? new DateTimeOffset(submission.SubmittedAtUtc.Value) : null),
            cancellationToken);

    /// <summary>
    ///     Finalizes an attempt so it can no longer be edited and enters it into grading.
    /// <para>VI: Hoàn tất lượt làm bài để khóa chỉnh sửa và chuyển sang chấm điểm.</para>
    /// </summary>
    [HttpPost("assessment-submissions/{submissionId:guid}/submit")]
    [EndpointSummary("Submit assessment / Nộp bài đánh giá")]
    public async Task<ActionResult<ApiResult<AssessmentSubmissionResult>>> SubmitSubmission(
        Guid submissionId,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new SubmitSubmissionCommand(submissionId), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<AssessmentSubmissionResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess && result.Data is not null
                ? new AssessmentSubmissionResult(result.Data.Id, result.Data.TestPaperId, "Submitted",
                    result.Data.Score, result.Data.SubmittedAtUtc.HasValue ? new DateTimeOffset(result.Data.SubmittedAtUtc.Value) : null)
                : null));
    }

    /// <summary>
    ///     Records a teacher's score and feedback for a submitted assessment.
    /// <para>VI: Ghi nhận điểm số và phản hồi của giáo viên cho bài đánh giá đã nộp.</para>
    /// </summary>
    [HttpPost("assessment-submissions/{submissionId:guid}/grades")]
    [EndpointSummary("Grade assessment submission / Chấm bài đánh giá")]
    public async Task<ActionResult<ApiResult<AssessmentSubmissionResult>>> GradeSubmission(
        Guid submissionId, [FromBody] GradeAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GradeSubmissionCommand(submissionId, request.Score), cancellationToken);
        return StatusCode(GetStatusCode(result.Status), new ApiResult<AssessmentSubmissionResult>(
            result.IsSuccess, result.Status.ToString().ToLowerInvariant(), result.Message,
            result.IsSuccess && result.Data is not null
                ? new AssessmentSubmissionResult(result.Data.Id, result.Data.TestPaperId, "Graded",
                    result.Data.Score, result.Data.SubmittedAtUtc.HasValue ? new DateTimeOffset(result.Data.SubmittedAtUtc.Value) : null)
                : null));
    }

    /// <summary>
    ///     Lists certificates issued to the current user.
    /// <para>VI: Liệt kê chứng chỉ đã cấp cho người dùng hiện tại.</para>
    /// </summary>
    [HttpGet("me/certificates")]
    [EndpointSummary("List my certificates / Liệt kê chứng chỉ của tôi")]
    public Task<ActionResult<ApiResult<PageResult<CertificateResult>>>> ListCertificates(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListMyCertificatesQuery(page, pageSize),
            result => new PageResult<CertificateResult>(
                result.Items.Select(item => new CertificateResult(item.Id, "Assessment certificate",
                    item.VerificationCode,
                    new DateTimeOffset(DateTime.SpecifyKind(item.IssuedAtUtc, DateTimeKind.Utc)),
                    "Issued")).ToArray(),
                result.Page, result.PageSize, result.TotalCount), cancellationToken);

    /// <summary>
    ///     Verifies a certificate code and returns its validity and issuer details.
    /// <para>VI: Xác minh mã chứng chỉ và trả về hiệu lực cùng thông tin đơn vị cấp.</para>
    /// </summary>
    [HttpGet("certificates/{verificationCode}/verification")]
    [AllowAnonymous]
    [EndpointSummary("Verify certificate / Xác minh chứng chỉ")]
    public Task<ActionResult<ApiResult<CertificateResult>>> VerifyCertificate(
        string verificationCode,
        CancellationToken cancellationToken) =>
        Execute(new VerifyCertificateQuery(verificationCode),
            result => new CertificateResult(Guid.Empty, result.TestPaperTitle ?? "Chứng chỉ", verificationCode,
                result.IssuedAtUtc, result.IsValid ? "Valid" : "Invalid"), cancellationToken);
}
