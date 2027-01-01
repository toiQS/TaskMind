using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskMind.ApplicationLayers.Features.Services.Assessments;
using TaskMind.ApplicationLayers.Models.Results;

namespace TaskMind.APIs.Controllers;

/// <summary>Creates skill test papers and manages assessment attempts.</summary>
public sealed class AssessmentsController(IMediator mediator) : ApiScaffoldControllerBase(mediator)
{
    [HttpGet("assessments/available")]
    [EndpointSummary("List available assessments")]
    public async Task<ActionResult<ApiResult<PageResult<AssessmentPaperSummary>>>> ListAvailable(
        [FromQuery] Guid? skillId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListAvailableAssessmentsQuery(page, pageSize, skillId),
            result => result, cancellationToken);

    [HttpGet("me/assessments")]
    [EndpointSummary("List my assessment papers")]
    public async Task<ActionResult<ApiResult<PageResult<AssessmentPaperSummary>>>> ListMyPapers(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListMyAssessmentPapersQuery(page, pageSize), result => result, cancellationToken);

    [HttpPost("me/assessments")]
    [EndpointSummary("Create a skill assessment paper")]
    public async Task<ActionResult<ApiResult<AssessmentPaperDetails>>> CreatePaper(
        [FromBody] CreateAssessmentPaperRequest request, CancellationToken cancellationToken) =>
        await Execute(new CreateAssessmentPaperCommand(request), result => result, cancellationToken);

    [HttpGet("assessments/{assessmentId:guid}")]
    [EndpointSummary("Get an assessment paper")]
    public async Task<ActionResult<ApiResult<AssessmentPaperDetails>>> GetPaper(
        Guid assessmentId, CancellationToken cancellationToken) =>
        await Execute(new GetAssessmentPaperQuery(assessmentId), result => result, cancellationToken);

    [HttpPost("assessments/{assessmentId:guid}/questions")]
    [EndpointSummary("Add a question to an assessment")]
    public async Task<ActionResult<ApiResult<AssessmentQuestionDetails>>> AddQuestion(
        Guid assessmentId, [FromBody] AddAssessmentQuestionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new AddAssessmentQuestionCommand(assessmentId, request), result => result, cancellationToken);

    [HttpDelete("assessments/{assessmentId:guid}/questions/{questionId:guid}")]
    [EndpointSummary("Remove an assessment question")]
    public async Task<ActionResult<ApiResult<OperationResult>>> RemoveQuestion(
        Guid assessmentId, Guid questionId, CancellationToken cancellationToken) =>
        await Execute(new RemoveAssessmentQuestionCommand(assessmentId, questionId),
            (success, message) => new OperationResult(questionId, success ? "success" : "failed", message),
            cancellationToken);

    [Authorize(Roles = "Admin")]
    [HttpGet("admin/assessments/pending")]
    [EndpointSummary("List assessment papers awaiting approval")]
    public async Task<ActionResult<ApiResult<PageResult<AssessmentPaperSummary>>>> ListPendingPapers(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListPendingAssessmentPapersQuery(page, pageSize), result => result, cancellationToken);

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/assessments/{assessmentId:guid}/decision")]
    [EndpointSummary("Approve or reject an assessment paper")]
    public async Task<ActionResult<ApiResult<OperationResult>>> DecidePaper(
        Guid assessmentId, [FromBody] AssessmentDecisionRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new DecideAssessmentPaperCommand(assessmentId, request.Approve),
            (success, message) => new OperationResult(assessmentId,
                success ? request.Approve ? "approved" : "rejected" : "failed", message),
            cancellationToken);

    [HttpGet("assessments/{assessmentId:guid}/submissions")]
    [EndpointSummary("List attempts for an assessment paper")]
    public async Task<ActionResult<ApiResult<PageResult<AssessmentAttemptSummary>>>> ListPaperAttempts(
        Guid assessmentId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListAssessmentAttemptsQuery(assessmentId, page, pageSize),
            result => result, cancellationToken);

    [HttpPost("assessments/{assessmentId:guid}/submissions")]
    [EndpointSummary("Start an assessment attempt")]
    public async Task<ActionResult<ApiResult<AssessmentAttemptDetails>>> StartAttempt(
        Guid assessmentId, CancellationToken cancellationToken) =>
        await Execute(new StartAssessmentAttemptCommand(assessmentId), result => result, cancellationToken);

    [HttpGet("me/assessment-submissions")]
    [EndpointSummary("List my assessment attempts")]
    public async Task<ActionResult<ApiResult<PageResult<AssessmentAttemptSummary>>>> ListMyAttempts(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListMyAssessmentAttemptsQuery(page, pageSize), result => result, cancellationToken);

    [HttpGet("assessment-submissions/{submissionId:guid}")]
    [EndpointSummary("Get an assessment attempt")]
    public async Task<ActionResult<ApiResult<AssessmentAttemptDetails>>> GetAttempt(
        Guid submissionId, CancellationToken cancellationToken) =>
        await Execute(new GetAssessmentAttemptQuery(submissionId), result => result, cancellationToken);

    [HttpPut("assessment-submissions/{submissionId:guid}/answers")]
    [EndpointSummary("Save an answer to an assessment attempt")]
    public async Task<ActionResult<ApiResult<AssessmentAttemptDetails>>> SaveAnswer(
        Guid submissionId, [FromBody] SaveAssessmentAnswerRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new SaveAssessmentAnswerCommand(submissionId, request), result => result, cancellationToken);

    [HttpPost("assessment-submissions/{submissionId:guid}/submit")]
    [EndpointSummary("Submit an assessment attempt")]
    public async Task<ActionResult<ApiResult<AssessmentAttemptDetails>>> SubmitAttempt(
        Guid submissionId, CancellationToken cancellationToken) =>
        await Execute(new SubmitAssessmentAttemptCommand(submissionId), result => result, cancellationToken);

    [Authorize(Roles = "Admin")]
    [HttpPost("assessment-submissions/{submissionId:guid}/grades")]
    [EndpointSummary("Grade an essay or file answer")]
    public async Task<ActionResult<ApiResult<AssessmentAttemptDetails>>> GradeAnswer(
        Guid submissionId, [FromBody] GradeAssessmentAnswerRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new GradeAssessmentAnswerCommand(submissionId, request), result => result, cancellationToken);
}

public sealed record AssessmentDecisionRequest(bool Approve);
