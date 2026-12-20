using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskMind.ApplicationLayer.Models.Common;
using TaskMind.InfrastructorLayer.SeedingDatas;

namespace TaskMind.APIs.Controllers;

/// <summary>Uploads an Excel workbook and seeds its data on request.</summary>
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/seeding")]
public sealed class AdminSeedingController(
    IExcelSeedingService seedingService,
    ILogger<AdminSeedingController> logger) : ControllerBase
{
    /// <summary>Seeds the database from an uploaded .xlsx workbook.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [EndpointSummary("Seed database from Excel / Nạp dữ liệu từ Excel")]
    [ProducesResponseType(typeof(ApiResult<SeedDataResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResult<SeedDataResponse>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResult<SeedDataResponse>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResult<SeedDataResponse>>> Seed(
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new ApiResult<SeedDataResponse>(
                false, "invalid_file", "Vui lòng gửi file Excel không rỗng.", null));

        if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new ApiResult<SeedDataResponse>(
                false, "invalid_file", "Chỉ chấp nhận file có định dạng .xlsx.", null));

        if (!await seedingService.IsDatabaseEmptyAsync(cancellationToken))
            return Conflict(new ApiResult<SeedDataResponse>(
                false, "database_not_empty", "Chỉ có thể seeding khi database đang trống.", null));

        try
        {
            await using var stream = file.OpenReadStream();
            var result = await seedingService.SeedAsync(stream, cancellationToken);
            var response = new SeedDataResponse(
                result.SeededEntityCount,
                result.SkippedOwnedEntityCount);

            return Ok(new ApiResult<SeedDataResponse>(
                true, "success", "Seeding hoàn tất.", response));
        }
        catch (InvalidDataException exception)
        {
            logger.LogWarning(exception, "File Excel gửi lên không hợp lệ.");
            return BadRequest(new ApiResult<SeedDataResponse>(
                false, "invalid_file", "File Excel không hợp lệ hoặc thiếu worksheet cần thiết.", null));
        }
        catch (FormatException exception)
        {
            logger.LogWarning(exception, "File Excel gửi lên chứa dữ liệu không đúng định dạng.");
            return BadRequest(new ApiResult<SeedDataResponse>(
                false, "invalid_file", "File Excel chứa dữ liệu không đúng định dạng.", null));
        }
        catch (ArgumentException exception)
        {
            logger.LogWarning(exception, "File Excel gửi lên không hợp lệ.");
            return BadRequest(new ApiResult<SeedDataResponse>(
                false, "invalid_file", "File Excel không hợp lệ hoặc thiếu worksheet cần thiết.", null));
        }
    }
}

/// <summary>Counts the records handled by an Excel seeding request.</summary>
public sealed record SeedDataResponse(int SeededEntityCount, int SkippedOwnedEntityCount);
