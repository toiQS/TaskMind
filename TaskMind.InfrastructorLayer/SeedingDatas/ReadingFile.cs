using ClosedXML.Excel;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using TaskMind.ApplicationLayer.Features.Organizations;

namespace TaskMind.InfrastructorLayer.SeedingDatas
{
    
    public static class ReadingFile
    {
        private static readonly Regex TypeRegex = new(
            @"^\s*(?:\[[^\]]*\]\s*)*(?:(?:public|internal|private|protected|abstract|sealed|static|partial|readonly|unsafe)\s+)*" +
            @"(?:class|record(?:\s+class|\s+struct)?|struct|enum|interface)\s+([A-Za-z_]\w*)",
            RegexOptions.Multiline | RegexOptions.Compiled);
        private static readonly string[] IgnoreFolders = { "bin", "obj", ".git", ".vs" };

        // ===== Đọc tên sheet =====


        // ===== Đọc tên sheet =====
        private static List<string> GetSheetNames(string path)
        {
            if (!File.Exists(path))
                throw new FileNotFoundException("Không tìm thấy file seed", path);

            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var workbook = new XLWorkbook(stream);

            return workbook.Worksheets.Select(s => s.Name.Trim()).ToList();
        }

        // ===== Quét nội dung file .cs để lấy tên class =====
        private static Dictionary<string, List<string>> GetDomainClasses(string rootPath)
        {
            if (!Directory.Exists(rootPath))
                throw new DirectoryNotFoundException($"Không tìm thấy thư mục: {rootPath}");

            var result = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

            var files = Directory.EnumerateFiles(rootPath, "*.cs", SearchOption.AllDirectories)
                .Where(f => !IsInIgnoredFolder(f, rootPath));

            foreach (var file in files)
            {
                var content = File.ReadAllText(file);

                foreach (Match m in TypeRegex.Matches(content))
                {
                    var className = m.Groups[1].Value;

                    if (!result.TryGetValue(className, out var list))
                        result[className] = list = new List<string>();

                    if (!list.Contains(file))
                        list.Add(file);
                }
            }

            return result;
        }

        private static bool IsInIgnoredFolder(string filePath, string rootPath)
        {
            var relative = Path.GetRelativePath(rootPath, filePath);
            var parts = relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            return parts.Take(parts.Length - 1)
                        .Any(p => IgnoreFolders.Contains(p, StringComparer.OrdinalIgnoreCase));
        }

        // ===== So khớp tên sheet với tên class (có xử lý số ít/số nhiều) =====
        private static string? FindMatchingKey(string sheetName, Dictionary<string, List<string>> classes)
        {
            foreach (var candidate in GetNameCandidates(sheetName))
            {
                if (classes.ContainsKey(candidate))
                    return candidate;

            }
            return null;
        }

        private static IEnumerable<string> GetNameCandidates(string name)
        {
            var clean = name.Replace(" ", "").Replace("_", "");

            yield return name;
            yield return clean;

            if (clean.EndsWith("ies", StringComparison.OrdinalIgnoreCase) && clean.Length > 3)
                yield return clean[..^3] + "y";   // Categories -> Category

            if (clean.EndsWith("ses", StringComparison.OrdinalIgnoreCase) && clean.Length > 3)
                yield return clean[..^2];         // Statuses -> Status

            if (clean.EndsWith("s", StringComparison.OrdinalIgnoreCase) && clean.Length > 1)
                yield return clean[..^1];         // Users -> User
        }
        private static string GetSolutionRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);

            while (dir != null && !dir.GetFiles("*.slnx").Any())
                dir = dir.Parent;

            return dir?.FullName
                ?? throw new DirectoryNotFoundException("Không tìm thấy file .slnx");
        }
        private static string GetProjectDir(string projectName)
        {
            var root = GetSolutionRoot();

            var csproj = Directory
                .EnumerateFiles(root, projectName + ".csproj", SearchOption.AllDirectories)
                .FirstOrDefault()
                ?? throw new FileNotFoundException($"Không tìm thấy project {projectName}");

            return Path.GetDirectoryName(csproj)!;
        }

        // ===== Đọc cấu trúc entity từ source =====
        private sealed record TypeInfo(
            string Name, string FullName, string Namespace, string? Base,
            bool IsClass, bool IsAbstract, List<string> Properties);

        private static Dictionary<string, TypeInfo> ParseTypes(IEnumerable<string> files)
        {
            var result = new Dictionary<string, TypeInfo>(StringComparer.OrdinalIgnoreCase);

            foreach (var file in files)
            {
                // Bỏ các dòng comment để không làm lệch việc đếm ngoặc.
                var code = Regex.Replace(File.ReadAllText(file), @"^\s*//.*$", "", RegexOptions.Multiline);
                var ns = Regex.Match(code, @"^\s*namespace\s+([\w\.]+)", RegexOptions.Multiline).Groups[1].Value;

                var spans = new List<(Match Decl, int Open, int Close)>();
                foreach (Match m in TypeRegex.Matches(code))
                {
                    var open = code.IndexOfAny(new[] { '{', ';' }, m.Index + m.Length);
                    if (open < 0 || code[open] == ';') continue;

                    var depth = 0;
                    var close = open;
                    for (; close < code.Length; close++)
                    {
                        if (code[close] == '{') depth++;
                        else if (code[close] == '}' && --depth == 0) break;
                    }
                    spans.Add((m, open, close));
                }

                foreach (var (decl, open, close) in spans)
                {
                    var name = decl.Groups[1].Value;
                    var outers = spans.Where(s => s.Open < decl.Index && s.Close > close)
                        .OrderBy(s => s.Open).Select(s => s.Decl.Groups[1].Value);

                    // Phần thân không gồm các type lồng bên trong.
                    var body = code.Substring(open, close - open);
                    foreach (var inner in spans.Where(s => s.Open > open && s.Close < close).OrderByDescending(s => s.Open))
                    {
                        var from = inner.Open - open;
                        if (from < body.Length)
                            body = body.Remove(from, Math.Min(inner.Close - inner.Open, body.Length - from));
                    }

                    var header = code.Substring(decl.Index + decl.Length, open - decl.Index - decl.Length);
                    var baseMatch = Regex.Match(header, @":\s*(\w+)");
                    var properties = Regex.Matches(body,
                            @"public\s+(?:virtual\s+)?[\w\.<>\?\[\]]+\s+(\w+)\s*\{\s*get;\s*(?:(?:private|protected|internal)\s+)?(?:set|init);")
                        .Select(m => m.Groups[1].Value).ToList();

                    result[name] = new TypeInfo(
                        name, string.Join('.', outers.Append(name)), ns,
                        baseMatch.Success ? baseMatch.Groups[1].Value : null,
                        Regex.IsMatch(decl.Value, @"\bclass\b"),
                        Regex.IsMatch(decl.Value, @"\babstract\b"),
                        properties);
                }
            }
            return result;
        }

        // Property của class và toàn bộ class cha.
        private static List<string> AllProperties(string name, Dictionary<string, TypeInfo> types)
        {
            var list = new List<string>();
            for (var current = name; current != null && types.TryGetValue(current, out var t); current = t.Base)
                list.AddRange(t.Properties);
            return list;
        }

        private static List<string> GetHeaders(string excelPath, string sheetName)
        {
            using var stream = new FileStream(excelPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var workbook = new XLWorkbook(stream);
            var sheet = workbook.Worksheets.First(s => s.Name.Trim() == sheetName);
            return sheet.Row(1).CellsUsed().Select(c => c.GetString().Trim()).ToList();
        }

        // ===== Sinh file Seeding{Class}Data.cs =====
        private static string? BuildSeedingFileContent(
            string sheetName, string className, string excelPath, Dictionary<string, TypeInfo> types)
        {
            if (!types.TryGetValue(className, out var type) || !type.IsClass)
                return null;

            var headers = GetHeaders(excelPath, sheetName);
            // Class abstract (vd. Account) thì tạo class con theo cột Discriminator.
            var derived = type.IsAbstract
                ? types.Values.Where(t => t.Base == type.Name && !t.IsAbstract).ToList()
                : new List<TypeInfo>();

            var sb = new StringBuilder();
            sb.AppendLine("using System.Collections.Generic;");
            sb.AppendLine("using System.Linq;");
            sb.AppendLine("using ClosedXML.Excel;");
            var namespaces = derived.Append(type).Select(t => t.Namespace).ToList();
            var all = AllProperties(type.Name, types);
            if (all.Contains("Address") && types.TryGetValue("Address", out var address))
                namespaces.Add(address.Namespace);
            if (all.Contains("Profile")) namespaces.Add(types["Profile"].Namespace);
            foreach (var ns in namespaces.Distinct())
                sb.AppendLine($"using {ns};");
            sb.AppendLine();
            sb.AppendLine("namespace TaskMind.InfrastructorLayer.SeedingDatas");
            sb.AppendLine("{");
            sb.AppendLine($"    public static class Seeding{type.Name}Data");
            sb.AppendLine("    {");
            sb.AppendLine($"        public const string SheetName = \"{sheetName}\";");
            sb.AppendLine();
            sb.AppendLine($"        public static List<{type.FullName}> Read(IXLWorksheet sheet)");
            sb.AppendLine("        {");
            sb.AppendLine($"            var result = new List<{type.FullName}>();");
            sb.AppendLine("            var columns = SeedHelper.Headers(sheet);");
            sb.AppendLine();
            sb.AppendLine("            foreach (var row in sheet.RowsUsed().Skip(1)) // bỏ dòng header");
            sb.AppendLine("            {");
            sb.AppendLine("                string Get(string column) => SeedHelper.Get(row, columns, column);");
            sb.AppendLine();

            if (derived.Count > 0)
            {
                sb.AppendLine($"                {type.FullName} item = Get(\"Discriminator\") switch");
                sb.AppendLine("                {");
                foreach (var d in derived)
                    sb.AppendLine($"                    \"{d.Name}\" => SeedHelper.Create<{d.FullName}>(),");
                sb.AppendLine("                    var other => throw new System.InvalidOperationException($\"Discriminator lạ: {other}\")");
                sb.AppendLine("                };");
            }
            else
            {
                sb.AppendLine($"                var item = SeedHelper.Create<{type.FullName}>();");
            }

            // Entity con gắn kèm tài khoản.
            var parts = new[] { "Profile", "Security" }
                .Where(p => all.Contains(p) && types.ContainsKey(p)).ToList();
            foreach (var part in parts)
            {
                var variable = part.ToLowerInvariant();
                sb.AppendLine($"                var {variable} = SeedHelper.Create<{types[part].Namespace}.{part}>();");
                sb.AppendLine($"                SeedHelper.Set(item, \"{part}\", {variable});");
            }

            foreach (var header in headers)
            {
                var column = header.Split(" (")[0].Replace(" ", "");
                if (column == "EndorserAccountId") column = "AccountId";
                if (!all.Contains(column) && column == "AccountId") column = "Id";
                if (!all.Contains(column) && column == "PriceAmount") column = "Price";
                if (!all.Contains(column) && column == "JoinedAtUtc") column = "CreatedAtUtc";

                var used = false;
                if (all.Contains(column))
                {
                    var currency = headers.Contains("Currency") ? ", Get(\"Currency\")" : "";
                    sb.AppendLine($"                SeedHelper.Set(item, \"{column}\", Get(\"{header}\"){currency});");
                    used = true;
                }
                foreach (var part in parts.Where(p => AllProperties(p, types).Contains(column)))
                {
                    sb.AppendLine($"                SeedHelper.Set({part.ToLowerInvariant()}, \"{column}\", Get(\"{header}\"));");
                    used = true;
                }
                // Thuộc tính chỉ có ở class con (vd. LinkedUserId).
                if (!used && derived.Any(d => d.Properties.Contains(column)))
                {
                    sb.AppendLine($"                SeedHelper.Set(item, \"{column}\", Get(\"{header}\"));");
                    used = true;
                }
                if (!used && !(all.Contains("Address") && column is "Street" or "City" or "Country"))
                    sb.AppendLine($"                // Cột \"{header}\": không có property tương ứng");
            }

            if (type.Name == "Account" && headers.Contains("CompanyId/SchoolId"))
            {
                sb.AppendLine("                var organizationId = Get(\"CompanyId/SchoolId\");");
                sb.AppendLine("                if (item is AdminCompany or Staff)");
                sb.AppendLine("                    SeedHelper.Set(item, \"CompanyId\", organizationId);");
                sb.AppendLine("                else if (item is AdminSchool or Student or Teacher)");
                sb.AppendLine("                    SeedHelper.Set(item, \"SchoolId\", organizationId);");
            }

            if (all.Contains("Address") && headers.Contains("Street"))
                sb.AppendLine("                SeedHelper.Set(item, \"Address\", new Address(Get(\"Street\"), Get(\"City\"), Get(\"Country\")));");

            sb.AppendLine();
            sb.AppendLine("                result.Add(item);");
            sb.AppendLine("            }");
            sb.AppendLine();
            sb.AppendLine("            return result;");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        // ===== Code dùng chung cho các file seeding (entity chỉ có setter private) =====
        private const string SeedHelperSource = """
            using System;
            using System.Collections.Generic;
            using System.Globalization;
            using System.Linq;
            using System.Reflection;
            using ClosedXML.Excel;

            namespace TaskMind.InfrastructorLayer.SeedingDatas
            {
                public static class SeedHelper
                {
                    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public |
                        BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

                    public static T Create<T>() where T : class
                    {
                        var ctor = typeof(T).GetConstructors(Members).OrderBy(c => c.GetParameters().Length).First();
                        var args = ctor.GetParameters()
                            .Select(p => p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null)
                            .ToArray();
                        return (T)ctor.Invoke(args);
                    }

                    public static Dictionary<string, int> Headers(IXLWorksheet sheet) =>
                        sheet.Row(1).CellsUsed().ToDictionary(c => c.GetString().Trim(), c => c.Address.ColumnNumber);

                    public static string Get(IXLRow row, Dictionary<string, int> columns, string column)
                    {
                        if (!columns.TryGetValue(column, out var index)) return "";
                        var cell = row.Cell(index);
                        var value = cell.HasFormula ? cell.CachedValue : cell.Value;
                        return value.ToString(CultureInfo.InvariantCulture).Trim();
                    }

                    public static void Set(object target, string name, object value, string currency = "VND")
                    {
                        PropertyInfo property = null;
                        for (var type = target.GetType(); type != null && property == null; type = type.BaseType)
                            property = type.GetProperty(name, Members);
                        if (property?.SetMethod == null) return;

                        if (value is string text)
                        {
                            if (text.Length == 0) return;
                            value = Parse(text, Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType, currency);
                        }
                        property.SetValue(target, value);
                    }

                    private static object Parse(string text, Type type, string currency)
                    {
                        var culture = CultureInfo.InvariantCulture;
                        DateTimeOffset Date() => DateTimeOffset.Parse(text, culture, DateTimeStyles.AssumeUniversal);

                        if (type == typeof(string)) return text;
                        if (type == typeof(Guid)) return Guid.Parse(text);
                        if (type.IsEnum) return Enum.Parse(type, text, true);
                        if (type == typeof(DateTimeOffset)) return Date();
                        if (type == typeof(DateTime)) return Date().UtcDateTime;
                        if (type == typeof(DateOnly)) return DateOnly.FromDateTime(Date().UtcDateTime);
                        if (type == typeof(TimeOnly)) return TimeOnly.Parse(text, culture);
                        if (type.Name == "Money")
                            return type.GetMethod("Of").Invoke(null, new object[]
                                { decimal.Parse(text, NumberStyles.Float, culture), currency });
                        if (type == typeof(decimal)) return decimal.Parse(text, NumberStyles.Float, culture);
                        return Convert.ChangeType(text, type, culture);
                    }
                }
            }
            """;

        public static void Handler(this IServiceCollection services)
        {
            services.AddServices();
            Console.OutputEncoding = Encoding.UTF8;

            var domainPath = GetProjectDir("TaskMind.DomainLayer");
            var infraPath = GetProjectDir("TaskMind.InfrastructorLayer");
            var excelPath = Path.Combine(infraPath, "SeedingDatas", "TaskMind_Demo_Seeding_Data_Large.xlsx");
            var seedPath = Path.Combine(infraPath, "SeedingDatas");
            var sheetNames = GetSheetNames(excelPath);
            var domainClasses = GetDomainClasses(domainPath); // tên class -> danh sách file chứa nó

            var types = ParseTypes(domainClasses.Values.SelectMany(f => f).Distinct());
            File.WriteAllText(Path.Combine(seedPath, "SeedHelper.cs"), SeedHelperSource, new UTF8Encoding(false));

            var matched = new List<(string Sheet, string ClassName, List<string> Files)>();
            var unmatched = new List<string>();

            foreach (var sheet in sheetNames)
            {
                var key = FindMatchingKey(sheet, domainClasses);
                if (key != null)
                {
                    matched.Add((sheet, key, domainClasses[key]));
                    var filePath = Path.Combine(seedPath, $"Seeding{key}Data.cs");
                    // Tạo khi chưa có file, hoặc file rỗng từ lần chạy trước.
                    if (!File.Exists(filePath) || new FileInfo(filePath).Length == 0)
                    {
                        var content = BuildSeedingFileContent(sheet, key, excelPath, types);
                        if (content != null)
                            File.WriteAllText(filePath, content, new UTF8Encoding(false));
                    }
                }
                else
                    unmatched.Add(sheet);
            }

            Console.WriteLine($"Tổng số sheet: {sheetNames.Count}");
            Console.WriteLine($"Tổng số class/type tìm thấy trong DomainLayer: {domainClasses.Count}");
            Console.WriteLine($"Số sheet trùng tên với class: {matched.Count}");
            Console.WriteLine($"Số sheet không trùng: {unmatched.Count}");
            Console.WriteLine();

            Console.WriteLine("=== Sheet TRÙNG class ===");
            foreach (var (sheet, className, files) in matched)
            {
                foreach (var file in files)
                {
                    var relative = Path.GetRelativePath(domainPath, file);
                    Console.WriteLine($"✔ {sheet}  ->  class {className}  ({relative})");
                }
            }

            Console.WriteLine();
            Console.WriteLine("=== Sheet KHÔNG trùng ===");
            foreach (var name in unmatched)
                Console.WriteLine($"✘ {name}");

        }

        public static IServiceCollection AddServices(this IServiceCollection services)
        {
            services.AddScoped<IExcelSeedingService, ExcelSeedingService>();
            return services;
        }

    }
}