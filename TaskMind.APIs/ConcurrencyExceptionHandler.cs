using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.APIs;

/// <summary>Người khác lưu trước giữa lúc đọc và lúc ghi.</summary>
public sealed class ConcurrencyExceptionHandler(ILogger<ConcurrencyExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DbUpdateConcurrencyException) return false;

        logger.LogWarning(exception, "Xung đột dữ liệu tại {Path}.", context.Request.Path.Value);
        context.Response.StatusCode = StatusCodes.Status409Conflict;
        await context.Response.WriteAsJsonAsync(ApiResponse.FromServiceResult(
            ServiceResult.Conflict("Dữ liệu đã được người khác thay đổi. Hãy tải lại rồi thử lại.")),
            cancellationToken);
        return true;
    }
}