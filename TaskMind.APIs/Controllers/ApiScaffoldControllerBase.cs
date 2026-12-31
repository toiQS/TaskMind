using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.APIs.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public abstract class ApiScaffoldControllerBase : ControllerBase
{
    private readonly IMediator _mediator;

    protected ApiScaffoldControllerBase(IMediator mediator)
    {
        _mediator = mediator;
    }

    protected IMediator Mediator => _mediator;

    protected async Task<ActionResult<ApiResult<TResponse>>> Execute<TData, TResponse>(
        IRequest<ServiceResult<TData>> request,
        Func<TData, TResponse> map,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(request, cancellationToken);
        var response = new ApiResult<TResponse>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            result.IsSuccess && result.Data is not null ? map(result.Data) : default);
        return StatusCode(GetStatusCode(result.Status), response);
    }

    protected async Task<ActionResult<ApiResult<TResponse>>> Execute<TResponse>(
        IRequest<ServiceResult> request,
        Func<bool, string, TResponse> map,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(request, cancellationToken);
        var response = new ApiResult<TResponse>(
            result.IsSuccess,
            result.Status.ToString().ToLowerInvariant(),
            result.Message,
            map(result.IsSuccess, result.Message));
        return StatusCode(GetStatusCode(result.Status), response);
    }

    protected static int GetStatusCode(ResultStatus status) =>
        status switch
        {
            ResultStatus.Success => StatusCodes.Status200OK,
            ResultStatus.NotFound => StatusCodes.Status404NotFound,
            ResultStatus.Failed => StatusCodes.Status400BadRequest,
            ResultStatus.Error => StatusCodes.Status500InternalServerError,
            ResultStatus.Unauthorized => StatusCodes.Status401Unauthorized,
            ResultStatus.Forbidden => StatusCodes.Status403Forbidden,
            ResultStatus.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };

    /// <summary>
    ///     Returns a typed 501 response while the endpoint's business handler is not
    ///     implemented.
    /// <para>VI: Trả về phản hồi 501 có kiểu dữ liệu cụ thể khi handler nghiệp vụ của endpoint
    ///     chưa được triển khai.</para>
    /// </summary>
    protected ActionResult<ApiResult<T>> NotImplemented<T>(string operation) =>
        StatusCode(
            StatusCodes.Status501NotImplemented,
            ApiResult<T>.NotImplemented(operation));
}
