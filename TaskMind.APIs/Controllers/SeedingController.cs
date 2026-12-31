using MediatR;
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

        public sealed class SeedingRequest
        {
            /// <summary>File .xlsx đã điền dữ liệu theo file mẫu.</summary>
            public IFormFile File { get; set; } = null!;

            /// <summary>true: XÓA SẠCH các bảng có sheet trong file trước khi nạp.</summary>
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

        /// <summary>Chạy thử: kiểm tra dữ liệu (kể cả khóa ngoại, unique) rồi rollback, không ghi vào CSDL.</summary>
        [HttpPost("preview")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxUploadBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
        public Task<IActionResult> Preview([FromForm] SeedingRequest request, CancellationToken ct) =>
            WorkingExcelAsync(request, isSeeding: false, ct);

        /// <summary>Nạp dữ liệu từ file Excel vào CSDL (tất cả hoặc không gì cả).</summary>
        [HttpPost("import")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaxUploadBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
        public Task<IActionResult> Import([FromForm] SeedingRequest request, CancellationToken ct) =>
            WorkingExcelAsync(request, isSeeding: true, ct);

        // ------------------------------------------------------------------ helpers

        private async Task<IActionResult> WorkingExcelAsync(SeedingRequest request, bool isSeeding, CancellationToken ct)
        {
            if (!IsSeedingEnabled()) return NotFound();

            var (path, error) = await SaveUploadAsync(request.File, ct);
            if (error is not null) return error;

            try
            {
                if (isSeeding && request.DeleteAllBeforeSeeding)
                    logger.LogWarning("Seeding: yêu cầu XÓA SẠCH dữ liệu trước khi nạp từ file {FileName}.", request.File.FileName);

                var result = await mediator.Send(
                    new WorkingExcelFileCommand(path!, isSeeding, request.DeleteAllBeforeSeeding), ct);

                return result.IsSuccess
                    ? Ok(new { message = result.Message })
                    : BadRequest(new { message = result.Message });
            }
            finally
            {
                TryDelete(path);
            }
        }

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
            try
            {
                await using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
                await file.CopyToAsync(stream, ct);
            }
            catch
            {
                TryDelete(path); // không để sót file tạm khi upload bị hủy hoặc lỗi
                throw;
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