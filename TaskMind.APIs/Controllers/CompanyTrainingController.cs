using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskMind.APIs.Controllers;

/// <summary>Company training-program endpoints for trainers, company administrators, and assignees.</summary>
[Authorize]
public sealed class CompanyTrainingController : ApiScaffoldControllerBase
{
    public CompanyTrainingController(IMediator mediator) : base(mediator) { }

    /// <summary>Lists training programs visible to the authenticated company member.</summary>
    [HttpGet("companies/{companyId:guid}/training-programs")]
    [EndpointSummary("List company training programs / Liệt kê chương trình đào tạo")]
    public async Task<ActionResult<ApiResult<PageResult<CompanyTrainingProgramResponse>>>> ListTrainingPrograms(
        Guid companyId,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        await Execute(new ListCompanyTrainingProgramsQuery(companyId, status, page, pageSize),
            result => result, cancellationToken);

    /// <summary>Returns a training program visible to the authenticated company member.</summary>
    [HttpGet("companies/{companyId:guid}/training-programs/{programId:guid}")]
    [EndpointSummary("Get company training program / Xem chương trình đào tạo")]
    public async Task<ActionResult<ApiResult<CompanyTrainingProgramResponse>>> GetTrainingProgram(
        Guid companyId,
        Guid programId,
        CancellationToken cancellationToken) =>
        await Execute(new GetCompanyTrainingProgramQuery(companyId, programId),
            result => result, cancellationToken);

    /// <summary>Submits a project-linked training program for company administrator review.</summary>
    [HttpPost("companies/{companyId:guid}/training-programs")]
    [EndpointSummary("Submit company training program / Gửi chương trình đào tạo")]
    [ProducesResponseType(typeof(ApiResult<CompanyTrainingProgramResponse>), StatusCodes.Status201Created)]
    public async Task<ActionResult<ApiResult<CompanyTrainingProgramResponse>>> SubmitTrainingProgram(
        Guid companyId,
        [FromBody] SubmitCompanyTrainingProgramRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(
            new SubmitCompanyTrainingProgramCommand(companyId, request), cancellationToken);
        var response = new ApiResult<CompanyTrainingProgramResponse>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.Data);
        if (!result.IsSuccess || result.Data is null)
            return StatusCode(GetStatusCode(result.Status), response);

        return CreatedAtAction(
            nameof(GetTrainingProgram),
            new { companyId, programId = result.Data.Id },
            response);
    }

    /// <summary>Approves a pending training program and assigns its company sequence number.</summary>
    [HttpPost("companies/{companyId:guid}/training-programs/{programId:guid}/approve")]
    [EndpointSummary("Approve training program / Duyệt chương trình đào tạo")]
    public async Task<ActionResult<ApiResult<CompanyTrainingProgramResponse>>> ApproveTrainingProgram(
        Guid companyId,
        Guid programId,
        CancellationToken cancellationToken) =>
        await Execute(new ApproveCompanyTrainingProgramCommand(companyId, programId),
            result => result, cancellationToken);

    /// <summary>Rejects a pending training program with a review reason.</summary>
    [HttpPost("companies/{companyId:guid}/training-programs/{programId:guid}/reject")]
    [EndpointSummary("Reject training program / Từ chối chương trình đào tạo")]
    public async Task<ActionResult<ApiResult<CompanyTrainingProgramResponse>>> RejectTrainingProgram(
        Guid companyId,
        Guid programId,
        [FromBody] RejectCompanyTrainingProgramRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new RejectCompanyTrainingProgramCommand(companyId, programId, request),
            result => result, cancellationToken);

    /// <summary>Assigns an approved program to an active staff member of the same company.</summary>
    [HttpPost("companies/{companyId:guid}/training-programs/{programId:guid}/assignment")]
    [EndpointSummary("Assign training program / Giao chương trình đào tạo")]
    public async Task<ActionResult<ApiResult<CompanyTrainingProgramResponse>>> AssignTrainingProgram(
        Guid companyId,
        Guid programId,
        [FromBody] AssignCompanyTrainingProgramRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new AssignCompanyTrainingProgramCommand(companyId, programId, request),
            result => result, cancellationToken);

    /// <summary>Updates a task's completion state for the staff member assigned to its program.</summary>
    [HttpPatch("companies/{companyId:guid}/training-programs/{programId:guid}/tasks/{taskId:guid}")]
    [EndpointSummary("Update training task / Cập nhật đầu việc đào tạo")]
    public async Task<ActionResult<ApiResult<CompanyTrainingProgramResponse>>> UpdateTrainingTask(
        Guid companyId,
        Guid programId,
        Guid taskId,
        [FromBody] UpdateCompanyTrainingTaskRequest request,
        CancellationToken cancellationToken) =>
        await Execute(new UpdateCompanyTrainingTaskCommand(companyId, programId, taskId, request),
            result => result, cancellationToken);
}
