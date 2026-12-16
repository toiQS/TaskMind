using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskMind.APIs.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public abstract class ApiScaffoldControllerBase : ControllerBase
{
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
