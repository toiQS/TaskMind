using ClosedXML.Excel;
using MediatR;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Seeding
{
    public class ReadingExcelFileCommand(string pathFile) : IRequest<ServiceResult<ExcelWorkbookData>>
    {
        public string PathFile { get; set; } = pathFile;
    }

    /// <summary>Toàn bộ nội dung file mẫu do <see cref="MakeExcelFileCommand"/> tạo, sau khi người dùng đã điền dữ liệu.</summary>
    public sealed record ExcelWorkbookData(string FilePath, IReadOnlyList<ExcelSheetData> Sheets);

    /// <summary>
    /// Một sheet = một bảng CSDL.
    /// Name là tên sheet hiển thị trong file (có thể là tiếng Việt).
    /// Columns là tên cột KỸ THUẬT trong CSDL (đã dịch ngược từ tiêu đề dòng 1; tiêu đề không nhận ra thì giữ nguyên).
    /// Rows là các dòng dữ liệu. TableName là tên bảng CSDL suy ra từ tên sheet.
    /// </summary>
    public sealed record ExcelSheetData(
        string Name,
        IReadOnlyList<string> Columns,
        IReadOnlyList<ExcelRow> Rows,
        string TableName);

    /// <summary>
    /// Một dòng dữ liệu. Values cùng thứ tự với Columns; mỗi giá trị là một trong:
    /// null (ô trống), string, bool, double, DateTime, TimeSpan.
    /// </summary>
    public sealed record ExcelRow(int RowNumber, object?[] Values);

    public class ReadingExcelFileHandler : IRequestHandler<ReadingExcelFileCommand, ServiceResult<ExcelWorkbookData>>
    {
        public Task<ServiceResult<ExcelWorkbookData>> Handle(
            ReadingExcelFileCommand request, CancellationToken cancellationToken)
            => Task.Run(() => Read(request.PathFile, cancellationToken), cancellationToken);

        private static ServiceResult<ExcelWorkbookData> Read(string pathFile, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(pathFile))
                return ServiceResult<ExcelWorkbookData>.Failure("Đường dẫn file không hợp lệ.");

            var fullPath = Path.GetFullPath(pathFile);
            if (!string.Equals(Path.GetExtension(fullPath), ".xlsx", StringComparison.OrdinalIgnoreCase))
                return ServiceResult<ExcelWorkbookData>.Failure("File đọc phải có đuôi .xlsx.");
            if (!File.Exists(fullPath))
                return ServiceResult<ExcelWorkbookData>.NotFound($"Không tìm thấy file: {fullPath}");

            try
            {
                // FileShare.ReadWrite: vẫn đọc được khi file đang được mở bằng Excel.
                using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var workbook = new XLWorkbook(stream);

                var sheets = new List<ExcelSheetData>();
                foreach (var worksheet in workbook.Worksheets)
                {
                    ct.ThrowIfCancellationRequested();

                    // Bỏ qua sheet phụ (vd: _Lists chứa dữ liệu cho dropdown).
                    if (worksheet.Name.StartsWith('_')) continue;

                    sheets.Add(ReadSheet(worksheet, ct));
                }

                var totalRows = sheets.Sum(s => s.Rows.Count);
                return ServiceResult<ExcelWorkbookData>.Success(
                    new ExcelWorkbookData(fullPath, sheets),
                    $"Đã đọc {sheets.Count} sheet, {totalRows} dòng dữ liệu.");
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return ServiceResult<ExcelWorkbookData>.Error($"Không thể đọc file Excel: {ex.Message}");
            }
        }

        private static ExcelSheetData ReadSheet(IXLWorksheet worksheet, CancellationToken ct)
        {
            // Tên sheet (có thể là tiếng Việt) -> tên bảng CSDL.
            var tableName = ExcelNaming.ResolveTable(worksheet.Name);

            // Dòng 1 là header (tên cột). Dừng ở ô header trống đầu tiên.
            var lastHeaderColumn = worksheet.Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0;
            var columns = new List<string>();
            for (var c = 1; c <= lastHeaderColumn; c++)
            {
                var header = ExcelNaming.CleanHeader(worksheet.Cell(1, c).GetString());
                if (header.Length == 0) break;

                // Tiêu đề (có thể là tiếng Việt) -> tên cột CSDL.
                columns.Add(ExcelNaming.ResolveColumn(tableName, header));
            }

            var rows = new List<ExcelRow>();
            if (columns.Count == 0)
                return new ExcelSheetData(worksheet.Name, columns, rows, tableName);

            var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;
            for (var r = 2; r <= lastRow; r++)
            {
                if (r % 1000 == 0) ct.ThrowIfCancellationRequested();

                var values = new object?[columns.Count];
                var hasData = false;
                for (var c = 0; c < columns.Count; c++)
                {
                    values[c] = ReadCell(worksheet.Cell(r, c + 1));
                    hasData |= values[c] is not null;
                }

                if (hasData) rows.Add(new ExcelRow(r, values)); // bỏ qua dòng trống hoàn toàn
            }

            return new ExcelSheetData(worksheet.Name, columns, rows, tableName);
        }

        private static object? ReadCell(IXLCell cell) => cell.DataType switch
        {
            XLDataType.Boolean => cell.GetBoolean(),
            XLDataType.Number => cell.GetDouble(),
            XLDataType.DateTime => cell.GetDateTime(),
            XLDataType.TimeSpan => cell.GetTimeSpan(),
            XLDataType.Text => NullIfWhiteSpace(cell.GetString()),
            _ => null // Blank, Error
        };

        private static string? NullIfWhiteSpace(string s) => string.IsNullOrWhiteSpace(s) ? null : s;
    }
}