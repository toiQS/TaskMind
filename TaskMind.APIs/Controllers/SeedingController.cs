using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace TaskMind.APIs.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/seeding")]
public sealed class SeedingController : ControllerBase
{
    [HttpGet("template")]
    public IActionResult DownloadTemplate() => NotImplemented(nameof(DownloadTemplate));

    [HttpPost("preview")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(50 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 50 * 1024 * 1024)]
    public IActionResult Preview() => NotImplemented(nameof(Preview));

    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(50 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 50 * 1024 * 1024)]
    public IActionResult Import() => NotImplemented(nameof(Import));

    private ObjectResult NotImplemented(string operation) =>
        StatusCode(StatusCodes.Status501NotImplemented, ApiResult<object>.NotImplemented(operation));
}
