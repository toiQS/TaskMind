using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskMind.APIs.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/seeding")]
public sealed class SeedingController : ControllerBase
{
    /// <summary>Tải mẫu Excel nhập dữ liệu hệ thống.</summary>
    [HttpGet("template")]
    public IActionResult DownloadTemplate() => NotImplemented(nameof(DownloadTemplate));

    /// <summary>Kiểm tra trước dữ liệu Excel mà không ghi vào cơ sở dữ liệu.</summary>
    [HttpPost("preview")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(50 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 50 * 1024 * 1024)]
    public IActionResult Preview() => NotImplemented(nameof(Preview));

    /// <summary>Nhập dữ liệu Excel vào cơ sở dữ liệu.</summary>
    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(50 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 50 * 1024 * 1024)]
    public IActionResult Import() => NotImplemented(nameof(Import));

    private ObjectResult NotImplemented(string operation) =>
        StatusCode(StatusCodes.Status501NotImplemented, ApiResult<object>.NotImplemented(operation));
}
