using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TaskMind.ApplicationLayer.Features.Administration;
using TaskMind.ApplicationLayer.Models.Admin;

namespace TaskMind.APIs.Controllers;

/// <summary>Endpoints for submitting and administering account access appeals.</summary>
[Authorize]
public sealed class AccountAccessAppealsController : ApiScaffoldControllerBase
{
    public AccountAccessAppealsController(IMediator mediator) : base(mediator) { }

    /// <summary>Submits an appeal using the account owner's credentials when login is unavailable.</summary>
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [HttpPost("auth/account-appeals")]
    [EndpointSummary("Submit appeal without a session / Gửi kháng nghị khi không đăng nhập được")]
    [ProducesResponseType(typeof(ApiResult<AccountAccessAppealResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResult<AccountAccessAppealResponse>), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ApiResult<AccountAccessAppealResponse>>> SubmitRestrictedAccountAppeal(
        [FromBody] SubmitRestrictedAccountAccessAppealRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(
            new SubmitRestrictedAccountAccessAppealCommand(request), cancellationToken);
        var response = new ApiResult<AccountAccessAppealResponse>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.Data);
        if (!result.IsSuccess || result.Data is null)
            return StatusCode(GetStatusCode(result.Status), response);

        return CreatedAtAction(
            nameof(GetAccountAppeal),
            new { appealId = result.Data.Id },
            response);
    }

    /// <summary>Checks an appeal's status using the account owner's credentials.</summary>
    [AllowAnonymous]
    [EnableRateLimiting("auth")]
    [HttpPost("auth/account-appeals/{appealId:guid}/status")]
    [EndpointSummary("Check appeal status without a session / Kiểm tra kháng nghị khi không đăng nhập được")]
    public Task<ActionResult<ApiResult<AccountAccessAppealResponse>>> GetRestrictedAccountAppeal(
        Guid appealId,
        [FromBody] AccountAccessAppealCredentialRequest request,
        CancellationToken cancellationToken) =>
        Execute(new GetRestrictedAccountAccessAppealQuery(appealId, request),
            result => result, cancellationToken);

    /// <summary>Submits an appeal for the authenticated account's paused or blocked status.</summary>
    [HttpPost("account-appeals")]
    [EndpointSummary("Submit account appeal / Gửi kháng nghị tài khoản")]
    [ProducesResponseType(typeof(ApiResult<AccountAccessAppealResponse>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResult<AccountAccessAppealResponse>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResult<AccountAccessAppealResponse>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResult<AccountAccessAppealResponse>>> SubmitAccountAppeal(
        [FromBody] SubmitAccountAccessAppealRequest request,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new SubmitAccountAccessAppealCommand(request), cancellationToken);
        var response = new ApiResult<AccountAccessAppealResponse>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.Data);
        if (!result.IsSuccess || result.Data is null)
            return StatusCode(GetStatusCode(result.Status), response);

        return CreatedAtAction(
            nameof(GetAccountAppeal),
            new { appealId = result.Data.Id },
            response);
    }

    /// <summary>Returns an appeal to its owner or to an active system administrator.</summary>
    [HttpGet("account-appeals/{appealId:guid}")]
    [EndpointSummary("Get account appeal / Xem kháng nghị tài khoản")]
    public Task<ActionResult<ApiResult<AccountAccessAppealResponse>>> GetAccountAppeal(
        Guid appealId,
        CancellationToken cancellationToken) =>
        Execute(new GetAccountAccessAppealQuery(appealId), result => result, cancellationToken);

    /// <summary>Lists account appeals for system administrators.</summary>
    [HttpGet("admin/account-appeals")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("List account appeals / Liệt kê kháng nghị tài khoản")]
    public Task<ActionResult<ApiResult<PageResult<AccountAccessAppealResponse>>>> ListAccountAppeals(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default) =>
        Execute(new ListAccountAccessAppealsQuery(status, page, pageSize),
            result => result, cancellationToken);

    /// <summary>Accepts or rejects an account appeal and records the administrative decision.</summary>
    [HttpPost("admin/account-appeals/{appealId:guid}/decision")]
    [Authorize(Roles = "Admin")]
    [EndpointSummary("Decide account appeal / Xử lý kháng nghị tài khoản")]
    public Task<ActionResult<ApiResult<OperationResult>>> DecideAccountAppeal(
        Guid appealId,
        [FromBody] DecideAccountAccessAppealRequest request,
        CancellationToken cancellationToken) =>
        Execute(new DecideAccountAccessAppealCommand(appealId, request),
            (success, message) => new OperationResult(
                appealId, success ? "success" : "failed", message),
            cancellationToken);
}
