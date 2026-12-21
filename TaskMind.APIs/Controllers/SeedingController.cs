using MediatR;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Seeding;

namespace TaskMind.APIs.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SeedingController(
        IMediator mediator,
        IWebHostEnvironment environment,
        IConfiguration configuration,
        ILogger<SeedingController> logger) : ControllerBase
    {
        private const long MaxUploadBytes = 50 * 1024 * 1024; // 50 MB
        private const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

        public class PreviewRequest
        {
            /// <summary>File .xlsx đã điền dữ liệu theo file mẫu.</summary>
            public IFormFile File { get; set; } = null!;
        }

        public sealed class ImportRequest : PreviewRequest
        {
            /// <summary>true: XÓA SẠCH mọi bảng trước khi nạp dữ liệu.</summary>
            public bool DeleteAllBeforeSeeding { get; set; }
        }

        /// <summary>Tải file Excel mẫu (mỗi bảng một sheet, có dòng tiêu đề, dropdown...).</summary>
        [HttpGet("template")]
        public async Task<IActionResult> DownloadTemplate(CancellationToken ct)
        {
            if (!IsSeedingEnabled()) return NotFound();

            var tempPath = NewTempPath();
            try
            {
                var result = await mediator.Send(new MakeExcelFileCommand(tempPath), ct);
                if (!result.IsSuccess) return BadRequest(new { message = result.Message });

                var bytes = await System.IO.File.ReadAllBytesAsync(tempPath, ct);
                return File(bytes, XlsxContentType, "task_mind_data_template.xlsx");
            }
            finally
            {
                TryDelete(tempPath);
            }
        }

        /// <summary>Xem nhanh nội dung file đã điền (tên sheet, cột, số dòng, 5 dòng đầu), không ghi DB.</summary>
        [HttpPost("preview")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxUploadBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
        public async Task<IActionResult> Preview([FromForm] PreviewRequest request, CancellationToken ct)
        {
            if (!IsSeedingEnabled()) return NotFound();

            var (path, error) = await SaveUploadAsync(request.File, ct);
            if (error is not null) return error;

            try
            {
                var result = await mediator.Send(new ReadingExcelFileCommand(path!), ct);
                if (!result.IsSuccess) return BadRequest(new { message = result.Message });

                var data = result.Data!;
                return Ok(new
                {
                    message = result.Message,
                    sheets = data.Sheets.Select(s => new
                    {
                        name = s.Name,
                        columns = s.Columns,
                        rowCount = s.Rows.Count,
                        sampleRows = s.Rows.Take(5).Select(r => new { r.RowNumber, r.Values })
                    })
                });
            }
            finally
            {
                TryDelete(path);
            }
        }

        /// <summary>Nạp dữ liệu từ file Excel vào CSDL (tất cả hoặc không gì cả).</summary>
        [HttpPost("import")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxUploadBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
        public async Task<IActionResult> Import([FromForm] ImportRequest request, CancellationToken ct)
        {
            if (!IsSeedingEnabled()) return NotFound();

            var (path, error) = await SaveUploadAsync(request.File, ct);
            if (error is not null) return error;

            try
            {
                if (request.DeleteAllBeforeSeeding)
                    logger.LogWarning("Seeding: yêu cầu XÓA SẠCH dữ liệu trước khi nạp từ file {FileName}.", request.File.FileName);

                var result = await mediator.Send(
                    new SeedingDataCommand(path!, request.DeleteAllBeforeSeeding), ct);

                return result.IsSuccess
                    ? Ok(new { message = result.Message })
                    : BadRequest(new { message = result.Message });
            }
            finally
            {
                TryDelete(path);
            }
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>Chỉ bật ở môi trường Development, hoặc khi cấu hình "Seeding:Enabled": true.</summary>
        private bool IsSeedingEnabled() =>
            environment.IsDevelopment() || configuration.GetValue<bool>("Seeding:Enabled");

        private static string NewTempPath() =>
            Path.Combine(Path.GetTempPath(), $"taskmind_{Guid.NewGuid():N}.xlsx");

        private async Task<(string? Path, IActionResult? Error)> SaveUploadAsync(IFormFile? file, CancellationToken ct)
        {
            if (file is null || file.Length == 0)
                return (null, BadRequest(new { message = "Chưa chọn file hoặc file rỗng." }));

            if (file.Length > MaxUploadBytes)
                return (null, BadRequest(new { message = $"File vượt quá {MaxUploadBytes / 1024 / 1024} MB." }));

            if (!string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
                return (null, BadRequest(new { message = "File phải có đuôi .xlsx." }));

            // Lưu ra file tạm với tên ngẫu nhiên, không dùng tên file do client gửi.
            var path = NewTempPath();
            await using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await file.CopyToAsync(stream, ct);
            }
            return (path, null);
        }

        private void TryDelete(string? path)
        {
            if (path is null) return;
            try { if (System.IO.File.Exists(path)) System.IO.File.Delete(path); }
            catch (Exception ex) { logger.LogWarning(ex, "Không xóa được file tạm {Path}.", path); }
        }
    }
}