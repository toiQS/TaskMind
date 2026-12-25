using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using TaskMind.ApplicationLayer.Features.Files;

namespace TaskMind.ApplicationLayer.Features.Seeding
{
    /// <summary>
    /// Nguồn duy nhất quyết định tên sheet / tên cột hiển thị trong file Excel mẫu.
    /// MakeExcelFileHandler, ReadingExcelFileHandler và SeedingDataHandler đều dùng lớp này,
    /// nên đổi tên ở đây là cả ba cùng đổi, không còn phải "sửa cho khớp" thủ công.
    /// Tên chưa khai báo sẽ tự động dùng lại tên kỹ thuật (tên bảng / tên cột trong CSDL).
    /// </summary>
    internal static class ExcelNaming
    {
        public const string HiddenSheetName = "_Lists";

        /// <summary>Các cột nhạy cảm không đưa vào file mẫu.</summary>
        public static readonly HashSet<string> SensitiveColumns = new(StringComparer.OrdinalIgnoreCase)
        {
            "PasswordHash", "RefreshToken", "EmailVerificationTokenHash",
            "PasswordResetTokenHash", "TokenHash"
        };

        /// <summary>
        /// Cột nhạy cảm, kể cả khi EF thêm tiền tố của owned type (vd: Security_PasswordHash).
        /// Make và Seeding phải dùng hàm này thay vì SensitiveColumns.Contains.
        /// </summary>
        public static bool IsSensitive(string column) =>
            SensitiveColumns.Contains(column) ||
            SensitiveColumns.Any(s => column.EndsWith("_" + s, StringComparison.OrdinalIgnoreCase));

        // ------------------------------------------------------------------ đọc translations.json
        // Khóa: "sheet:Bảng", "col:Cột", "col:Bảng.Cột" (sửa tay cho riêng một bảng, được ưu tiên).
        private static readonly object Sync = new();
        private static Dictionary<string, string> _map = new(StringComparer.OrdinalIgnoreCase);
        private static DateTime _loadedAt;

        private static Dictionary<string, string> Map
        {
            get
            {
                lock (Sync)
                {
                    var path = FileSupport.GetTranslationFile();
                    var writtenAt = File.GetLastWriteTimeUtc(path);
                    if (File.Exists(path) && writtenAt != _loadedAt)
                    {
                        var data = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? new();
                        _map = new(data, StringComparer.OrdinalIgnoreCase);

                        // Từ đã dịch dạng cũ ("Users": "Người dùng") dùng được cho cả tên sheet và tên cột.
                        foreach (var (name, label) in data.Where(x => !x.Key.Contains(':')))
                        {
                            _map.TryAdd($"sheet:{name}", label);
                            _map.TryAdd($"col:{name}", label);
                        }
                        _loadedAt = writtenAt;
                    }
                    return _map;
                }
            }
        }

        public static bool HasSheetLabel(string table) => Map.ContainsKey($"sheet:{table}");

        public static bool HasColumnLabel(string table, string column) =>
            Map.ContainsKey($"col:{table}.{column}") || Map.ContainsKey($"col:{column}");

        /// <summary>Chuẩn hóa Unicode (NFC), gộp khoảng trắng và xuống dòng, để chữ tiếng Việt gõ theo cách nào cũng so sánh được.</summary>
        public static string Key(string? value) =>
            Regex.Replace((value ?? string.Empty).Normalize(NormalizationForm.FormC), @"\s+", " ").Trim();

        /// <summary>Tên sheet. Bản dịch bị trùng hoặc dài quá 31 ký tự thì giữ tên bảng để đọc ngược được.</summary>
        public static string Sheet(string table)
        {
            var map = Map;
            if (!map.TryGetValue($"sheet:{table}", out var value)) return table;

            var label = Key(value);
            var duplicated = map.Count(x => x.Key.StartsWith("sheet:", StringComparison.OrdinalIgnoreCase)
                && string.Equals(Key(x.Value), label, StringComparison.OrdinalIgnoreCase)) > 1;

            return label.Length is 0 or > 31 || label.IndexOfAny("[]:*?/\\".ToCharArray()) >= 0 || duplicated
                ? table
                : label;
        }

        /// <summary>Nhãn cột. Hai cột khác nhau cùng bản dịch thì thêm tên cột: "Nhãn (TênCột)".</summary>
        private static string Column(string table, string column)
        {
            var map = Map;
            if (!map.TryGetValue($"col:{table}.{column}", out var value) &&
                !map.TryGetValue($"col:{column}", out value))
                return column;

            var label = Key(value).TrimEnd('*').TrimEnd();
            if (label.Length == 0) return column;

            var shared = map
                .Where(x => x.Key.StartsWith("col:", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(Key(x.Value), label, StringComparison.OrdinalIgnoreCase))
                .Select(x => x.Key[4..].Split('.')[^1])
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count() > 1;

            return shared ? $"{label} ({column})" : label;
        }

        public static Dictionary<string, string> BuildColumnLabels(string table, IEnumerable<string> columns) =>
            columns.Distinct(StringComparer.OrdinalIgnoreCase)
                .ToDictionary(c => c, c => Column(table, c), StringComparer.OrdinalIgnoreCase);

        /// <summary>Bỏ khoảng trắng, dấu " *" đánh dấu cột bắt buộc, và chuẩn hóa Unicode.</summary>
        public static string CleanHeader(string header)
        {
            header = Key(header);
            if (header.EndsWith('*')) header = header[..^1].TrimEnd();
            return header;
        }

        /// <summary>Đặt tên sheet hợp lệ cho Excel (tối đa 31 ký tự, bỏ ký tự cấm, không trùng).</summary>
        public static string MakeSheetName(string tableName, HashSet<string> used)
        {
            var clean = new string(Key(tableName).Where(ch => !"[]:*?/\\".Contains(ch)).ToArray());
            if (clean.Length == 0) clean = "Sheet";
            if (clean.Length > 31) clean = clean[..31];

            var name = clean;
            for (var i = 2; !used.Add(name); i++)
            {
                var suffix = $"_{i}";
                name = clean[..Math.Min(clean.Length, 31 - suffix.Length)] + suffix;
            }
            return name;
        }

        /// <summary>Từ tên sheet suy ra tên bảng; không nhận ra thì coi như đã là tên kỹ thuật.</summary>
        public static string ResolveTable(string sheetName)
        {
            var key = Key(sheetName);
            foreach (var entry in Map.Keys.Where(k => k.StartsWith("sheet:", StringComparison.OrdinalIgnoreCase)))
            {
                var table = entry[6..];
                if (string.Equals(Sheet(table), key, StringComparison.OrdinalIgnoreCase))
                    return table;
            }
            return key;
        }

        /// <summary>Từ tiêu đề cột suy ra tên cột CSDL; không nhận ra thì coi như đã là tên kỹ thuật.</summary>
        public static string ResolveColumn(string table, string header)
        {
            var key = CleanHeader(header);
            foreach (var entry in Map.Keys.Where(k => k.StartsWith("col:", StringComparison.OrdinalIgnoreCase)))
            {
                var parts = entry[4..].Split('.');
                if (parts.Length == 2 && !string.Equals(parts[0], table, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (string.Equals(Column(table, parts[^1]), key, StringComparison.OrdinalIgnoreCase))
                    return parts[^1];
            }
            return key;
        }
    }
}