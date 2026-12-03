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
