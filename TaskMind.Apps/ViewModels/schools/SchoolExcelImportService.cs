using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using TaskMind.Apps.Models.Schools;

namespace TaskMind.Apps.ViewModels.Schools;

internal static class SchoolExcelImportService
{
    private static readonly XNamespace SpreadsheetNamespace =
        "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace DocumentRelationshipNamespace =
        "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PackageRelationshipNamespace =
        "http://schemas.openxmlformats.org/package/2006/relationships";

    public static IReadOnlyList<SchoolSubjectImportRow> ReadSubjects(string filePath)
    {
        using var archive = ZipFile.OpenRead(filePath);
        var rows = ReadWorksheetRows(archive);

        if (rows.Count == 0)
            throw new InvalidDataException("Trang tính không có dữ liệu.");

        var nameColumn = -1;
        var detailColumn = -1;
        foreach (var (column, value) in rows[0])
        {
            var header = NormalizeHeader(value);
            if (header is "tenbomon" or "tenmonhoc" or "subject" or "subjectname" or "name")
                nameColumn = column;
            else if (header is "mota" or "thongtin" or "description" or "detail" or "ghichu")
                detailColumn = column;
        }

        if (nameColumn < 0)
            throw new InvalidDataException("Dòng đầu tiên cần có cột “Tên bộ môn”.");

        var results = new List<SchoolSubjectImportRow>();
        foreach (var row in rows.Skip(1))
        {
            row.TryGetValue(nameColumn, out var name);
            if (string.IsNullOrWhiteSpace(name))
                continue;

            row.TryGetValue(detailColumn, out var detail);
            results.Add(new SchoolSubjectImportRow(name.Trim(), detail?.Trim() ?? string.Empty));
        }

        return results;
    }

    public static IReadOnlyList<SchoolScheduleImportRow> ReadSchedules(string filePath)
    {
        using var archive = ZipFile.OpenRead(filePath);
        var rows = ReadWorksheetRows(archive);
        var headers = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (column, value) in rows[0])
        {
            if (string.IsNullOrWhiteSpace(value))
                continue;

            if (!headers.TryAdd(NormalizeHeader(value), column))
                throw new InvalidDataException("Dòng đầu tiên có tên cột bị trùng.");
        }

        var subjectColumn = FindColumn(headers, "tenmonhoc", "tenbomon", "monhoc", "subject", "subjectname");
        var teacherColumn = FindColumn(headers, "giangvien", "nguoiday", "teacher", "teachername");
        var daysColumn = FindColumn(headers, "thuhoc", "ngayhoc", "lichhoc", "days", "scheduledays");
        var startColumn = FindColumn(headers, "giobatdau", "starttime", "timestart");
        var endColumn = FindColumn(headers, "gioketthuc", "endtime", "timeend");
        var locationColumn = FindColumn(headers, "phonghoc", "diadiem", "room", "location");
        var capacityColumn = FindColumn(headers, "sisotoida", "siso", "capacity", "enrollmentlimit");
        var registrationColumn = FindColumn(headers, "modangky", "dangky", "registrationopen", "openregistration");

        if (subjectColumn < 0 || teacherColumn < 0 || daysColumn < 0 ||
            startColumn < 0 || endColumn < 0 || locationColumn < 0)
        {
            throw new InvalidDataException(
                "Dòng đầu tiên cần có các cột: Tên môn học, Giảng viên, Thứ học, Giờ bắt đầu, Giờ kết thúc và Phòng học.");
        }

        var results = new List<SchoolScheduleImportRow>();
        for (var rowIndex = 1; rowIndex < rows.Count; rowIndex++)
        {
            var row = rows[rowIndex];
            var subjectName = GetCell(row, subjectColumn);
            if (string.IsNullOrWhiteSpace(subjectName))
                continue;

            var teacherName = GetCell(row, teacherColumn);
            var scheduleDays = GetCell(row, daysColumn);
            var startTime = NormalizeExcelTime(GetCell(row, startColumn));
            var endTime = NormalizeExcelTime(GetCell(row, endColumn));
            var location = GetCell(row, locationColumn);
            if (string.IsNullOrWhiteSpace(teacherName) ||
                string.IsNullOrWhiteSpace(scheduleDays) ||
                string.IsNullOrWhiteSpace(startTime) ||
                string.IsNullOrWhiteSpace(endTime) ||
                string.IsNullOrWhiteSpace(location))
            {
                throw new InvalidDataException($"Dòng {rowIndex + 1}: thiếu thông tin lịch hoặc giảng viên.");
            }

            var capacityText = GetCell(row, capacityColumn);
            var capacity = 30;
            if (!string.IsNullOrWhiteSpace(capacityText) &&
                (!int.TryParse(capacityText, NumberStyles.Integer, CultureInfo.InvariantCulture, out capacity) ||
                 capacity <= 0))
            {
                throw new InvalidDataException($"Dòng {rowIndex + 1}: sĩ số tối đa phải là số nguyên dương.");
            }

            var registrationText = NormalizeHeader(GetCell(row, registrationColumn));
            var isRegistrationOpen = registrationText switch
            {
                "" or "dong" or "closed" or "khong" or "false" or "no" or "0" => false,
                "mo" or "open" or "co" or "true" or "yes" or "1" => true,
                _ => throw new InvalidDataException(
                    $"Dòng {rowIndex + 1}: cột Mở đăng ký chỉ nhận Có/Không hoặc Mở/Đóng.")
            };

            results.Add(new SchoolScheduleImportRow(
                subjectName.Trim(),
                teacherName.Trim(),
                scheduleDays.Trim(),
                startTime,
                endTime,
                location.Trim(),
                capacity,
                isRegistrationOpen));
        }

        return results;
    }

    public static IReadOnlyList<SchoolStudentImportRow> ReadStudents(string filePath)
    {
        using var archive = ZipFile.OpenRead(filePath);
        var rows = ReadWorksheetRows(archive);
        var headers = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (column, value) in rows[0])
        {
            if (string.IsNullOrWhiteSpace(value))
                continue;

            if (!headers.TryAdd(NormalizeHeader(value), column))
                throw new InvalidDataException("Dòng đầu tiên có tên cột bị trùng.");
        }

        var codeColumn = FindColumn(headers, "mahocvien", "studentcode", "studentid", "code");
        var nameColumn = FindColumn(headers, "hovaten", "hoten", "tenhocvien", "name", "studentname");
        var yearColumn = FindColumn(headers, "namhoc", "academicyear", "schoolyear");
        var cohortColumn = FindColumn(headers, "khoa", "cohort", "cohortname");
        var teacherColumn = FindColumn(headers, "giangvienphutrach", "giangvien", "assignedteacher", "teacher");
        var statusColumn = FindColumn(headers, "tinhtrang", "trangthai", "admissionstatus", "status");
        var coursesColumn = FindColumn(headers, "mondangky", "monhoc", "registeredcourses", "courses");

        if (codeColumn < 0 || nameColumn < 0 || yearColumn < 0 || cohortColumn < 0)
        {
            throw new InvalidDataException(
                "Dòng đầu tiên cần có các cột bắt buộc: Mã học viên, Họ và tên, Năm học, Khóa.");
        }

        var results = new List<SchoolStudentImportRow>();
        for (var index = 1; index < rows.Count; index++)
        {
            var row = rows[index];
            if (row.Values.All(string.IsNullOrWhiteSpace))
                continue;

            var studentCode = GetCell(row, codeColumn);
            var name = GetCell(row, nameColumn);
            var academicYear = GetCell(row, yearColumn);
            var cohort = GetCell(row, cohortColumn);
            if (string.IsNullOrWhiteSpace(studentCode) ||
                string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(academicYear) ||
                string.IsNullOrWhiteSpace(cohort))
            {
                throw new InvalidDataException(
                    $"Dòng {index + 1}: thiếu mã học viên, họ tên, năm học hoặc khóa.");
            }

            results.Add(new SchoolStudentImportRow(
                index + 1,
                studentCode,
                name,
                academicYear,
                cohort,
                GetCell(row, teacherColumn),
                GetCell(row, statusColumn),
                GetCell(row, coursesColumn)));
        }

        return results;
    }

    private static IReadOnlyList<Dictionary<int, string>> ReadWorksheetRows(ZipArchive archive)
    {
        var workbook = ReadXml(archive, "xl/workbook.xml");
        var firstSheet = workbook.Root?
            .Element(SpreadsheetNamespace + "sheets")?
            .Elements(SpreadsheetNamespace + "sheet")
            .FirstOrDefault() ?? throw new InvalidDataException("Tệp Excel không có trang tính.");
        var relationshipId = (string?)firstSheet.Attribute(DocumentRelationshipNamespace + "id")
            ?? throw new InvalidDataException("Không tìm thấy tham chiếu trang tính trong tệp Excel.");

        var relationships = ReadXml(archive, "xl/_rels/workbook.xml.rels");
        var relationship = relationships.Root?
            .Elements(PackageRelationshipNamespace + "Relationship")
            .FirstOrDefault(element => (string?)element.Attribute("Id") == relationshipId)
            ?? throw new InvalidDataException("Không tìm thấy dữ liệu của trang tính đầu tiên.");
        var worksheetPath = ResolveWorksheetPath((string?)relationship.Attribute("Target")
            ?? throw new InvalidDataException("Đường dẫn trang tính không hợp lệ."));
        var worksheet = ReadXml(archive, worksheetPath);
        var sharedStrings = ReadSharedStrings(archive);
        var rows = worksheet.Root?
            .Element(SpreadsheetNamespace + "sheetData")?
            .Elements(SpreadsheetNamespace + "row")
            .Select(row => ReadRow(row, sharedStrings))
            .Where(row => row.Count > 0)
            .ToArray() ?? [];

        if (rows.Length == 0)
            throw new InvalidDataException("Trang tính không có dữ liệu.");

        return rows;
    }

    private static int FindColumn(IReadOnlyDictionary<string, int> headers, params string[] aliases)
    {
        foreach (var alias in aliases)
        {
            if (headers.TryGetValue(alias, out var column))
                return column;
        }

        return -1;
    }

    private static string GetCell(IReadOnlyDictionary<int, string> row, int column) =>
        column >= 0 && row.TryGetValue(column, out var value) ? value.Trim() : string.Empty;

    private static string NormalizeExcelTime(string value)
    {
        if (decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var fraction) &&
            fraction >= 0 && fraction < 1)
        {
            var minutes = (int)Math.Round((double)(fraction * 1440), MidpointRounding.AwayFromZero);
            return TimeOnly.MinValue.AddMinutes(minutes % 1440).ToString("HH:mm", CultureInfo.InvariantCulture);
        }

        return value.Trim();
    }

    private static XDocument ReadXml(ZipArchive archive, string partPath)
    {
        var entry = archive.GetEntry(partPath)
            ?? throw new InvalidDataException($"Không tìm thấy thành phần “{partPath}” trong tệp Excel.");
        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        });
        return XDocument.Load(reader);
    }

    private static IReadOnlyList<string> ReadSharedStrings(ZipArchive archive)
    {
        var entry = archive.GetEntry("xl/sharedStrings.xml");
        if (entry is null)
            return Array.Empty<string>();

        using var stream = entry.Open();
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        });
        var document = XDocument.Load(reader);
        return document.Root?
            .Elements(SpreadsheetNamespace + "si")
            .Select(item => string.Concat(item.Descendants(SpreadsheetNamespace + "t").Select(text => text.Value)))
            .ToArray() ?? Array.Empty<string>();
    }

    private static Dictionary<int, string> ReadRow(XElement row, IReadOnlyList<string> sharedStrings)
    {
        var values = new Dictionary<int, string>();
        foreach (var cell in row.Elements(SpreadsheetNamespace + "c"))
        {
            var reference = (string?)cell.Attribute("r");
            if (reference is null)
                continue;

            var column = GetColumnIndex(reference);
            var type = (string?)cell.Attribute("t");
            var value = type == "inlineStr"
                ? string.Concat(cell.Descendants(SpreadsheetNamespace + "t").Select(text => text.Value))
                : cell.Element(SpreadsheetNamespace + "v")?.Value ?? string.Empty;

            if (type == "s")
            {
                if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var index))
                    throw new InvalidDataException("Chỉ mục chuỗi trong tệp Excel không hợp lệ.");
                if (index < 0 || index >= sharedStrings.Count)
                    throw new InvalidDataException("Chỉ mục chuỗi trong tệp Excel không hợp lệ.");
                value = sharedStrings[index];
            }

            values[column] = value;
        }

        return values;
    }

    private static int GetColumnIndex(string cellReference)
    {
        var column = 0;
        foreach (var character in cellReference)
        {
            var isUppercase = character >= 'A' && character <= 'Z';
            var isLowercase = character >= 'a' && character <= 'z';
            if (!isUppercase && !isLowercase)
                break;

            var normalized = char.ToUpperInvariant(character);
            column = checked(column * 26 + normalized - 'A' + 1);
        }

        if (column == 0)
            throw new InvalidDataException($"Địa chỉ ô “{cellReference}” không hợp lệ.");

        return column;
    }

    private static string NormalizeHeader(string value)
    {
        var normalized = value.Replace('đ', 'd').Replace('Đ', 'D').Normalize(NormalizationForm.FormD);
        return string.Concat(normalized
            .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            .Where(char.IsLetterOrDigit))
            .ToLowerInvariant();
    }

    private static string ResolveWorksheetPath(string target)
    {
        var parts = target.StartsWith("/", StringComparison.Ordinal)
            ? new List<string>()
            : new List<string> { "xl" };

        foreach (var part in target.Split('/'))
        {
            if (part.Length == 0 || part == ".")
                continue;
            if (part == "..")
            {
                if (parts.Count == 0)
                    throw new InvalidDataException("Đường dẫn trang tính nằm ngoài tệp Excel.");
                parts.RemoveAt(parts.Count - 1);
                continue;
            }

            parts.Add(part);
        }

        if (parts.Count == 0)
            throw new InvalidDataException("Đường dẫn trang tính không hợp lệ.");

        return string.Join("/", parts);
    }
}
