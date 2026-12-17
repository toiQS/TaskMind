using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace TaskMind.Consoles
{
    internal class Program
    {
        private sealed record ColumnSchema(string PropertyName, int ColumnOffset);

        public static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            if (args.Length > 2)
                throw new ArgumentException("Cách dùng: TaskMind.Consoles [đường-dẫn-excel] [thư-mục-output]");

            var projectDir = GetProjectDir("TaskMind.Consoles");
            var excelPath = args.Length > 0
                ? Path.GetFullPath(args[0])
                : Path.Combine(projectDir, "TaskMind_Demo_Seeding_Data_Large.xlsx");
            var outputDir = args.Length > 1
                ? Path.GetFullPath(args[1])
                : projectDir;

            var generatedCount = GenerateSeedingFiles(excelPath, outputDir);
            Console.WriteLine($"Đã tạo {generatedCount} file seeding từ: {excelPath}");
            Console.WriteLine($"Thư mục output: {outputDir}");
        }

        private static int GenerateSeedingFiles(string excelPath, string outputDir)
        {
            if (!File.Exists(excelPath))
                throw new FileNotFoundException("Không tìm thấy file Excel.", excelPath);

            Directory.CreateDirectory(outputDir);

            using var stream = new FileStream(excelPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var workbook = new XLWorkbook(stream);

            var usedClassNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var generatedCount = 0;

            foreach (var sheet in workbook.Worksheets)
            {
                var className = CreateIdentifier(sheet.Name, "Sheet");

                if (!usedClassNames.Add(className))
                    throw new InvalidDataException($"Tên sheet sau khi chuẩn hóa bị trùng: {sheet.Name}");

                var columns = ReadColumns(sheet);
                var content = BuildSeedingFileContent(sheet.Name, className, columns);
                var filePath = Path.Combine(outputDir, $"Seeding{className}Data.cs");

                File.WriteAllText(filePath, content, new UTF8Encoding(false));
                generatedCount++;
            }

            return generatedCount;
        }

        private static List<ColumnSchema> ReadColumns(IXLWorksheet sheet)
        {
            var range = sheet.RangeUsed();
            if (range is null)
                return new List<ColumnSchema>();

            var headerRow = range.FirstRow().RowNumber();
            var firstColumn = range.FirstColumn().ColumnNumber();
            var lastColumn = range.LastColumn().ColumnNumber();
            var usedPropertyNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var columns = new List<ColumnSchema>();

            for (var column = firstColumn; column <= lastColumn; column++)
            {
                var header = sheet.Cell(headerRow, column).GetString().Trim();
                var propertyName = CreateIdentifier(header, "Column");
                propertyName = MakeUnique(propertyName, usedPropertyNames);

                columns.Add(new ColumnSchema(propertyName, column - firstColumn));
            }

            return columns;
        }

        private static string BuildSeedingFileContent(
            string sheetName,
            string className,
            IReadOnlyList<ColumnSchema> columns)
        {
            var sb = new StringBuilder();

            sb.AppendLine("using ClosedXML.Excel;");
            sb.AppendLine("using System.Collections.Generic;");
            sb.AppendLine("using System.Linq;");
            sb.AppendLine();
            sb.AppendLine("namespace TaskMind.Consoles.SeedingDatas");
            sb.AppendLine("{");
            sb.AppendLine($"    public static class Seeding{className}Data");
            sb.AppendLine("    {");
            sb.AppendLine($"        public const string SheetName = \"{EscapeStringLiteral(sheetName)}\";");
            sb.AppendLine();
            sb.AppendLine($"        public static IReadOnlyList<{className}SeedRow> Read(IXLWorksheet sheet)");
            sb.AppendLine("        {");
            sb.AppendLine($"            var result = new List<{className}SeedRow>();");
            sb.AppendLine("            var range = sheet.RangeUsed();");
            sb.AppendLine("            if (range is null)");
            sb.AppendLine("                return result;");
            sb.AppendLine();
            sb.AppendLine("            var firstColumn = range.FirstColumn().ColumnNumber();");
            sb.AppendLine("            foreach (var row in range.RowsUsed().Skip(1))");
            sb.AppendLine("            {");
            sb.AppendLine($"                result.Add(new {className}SeedRow");
            sb.AppendLine("                {");

            foreach (var column in columns)
            {
                sb.AppendLine(
                    $"                    {column.PropertyName} = GetString(row, firstColumn + {column.ColumnOffset}),");
            }

            sb.AppendLine("                });");
            sb.AppendLine("            }");
            sb.AppendLine();
            sb.AppendLine("            return result;");
            sb.AppendLine("        }");
            sb.AppendLine();
            sb.AppendLine("        private static string GetString(IXLRangeRow row, int column)");
            sb.AppendLine("        {");
            sb.AppendLine("            return row.Cell(column).GetString().Trim();");
            sb.AppendLine("        }");
            sb.AppendLine("    }");
            sb.AppendLine();
            sb.AppendLine($"    public sealed class {className}SeedRow");
            sb.AppendLine("    {");

            foreach (var column in columns)
            {
                sb.AppendLine(
                    $"        public string {column.PropertyName} {{ get; set; }} = string.Empty;");
            }

            sb.AppendLine("    }");
            sb.AppendLine("}");

            return sb.ToString();
        }

        private static string CreateIdentifier(string value, string fallback)
        {
            var result = new StringBuilder();
            var upperNext = true;

            foreach (var character in value)
            {
                if (!char.IsLetterOrDigit(character))
                {
                    upperNext = true;
                    continue;
                }

                result.Append(upperNext ? char.ToUpperInvariant(character) : character);
                upperNext = false;
            }

            if (result.Length == 0)
                result.Append(fallback);

            if (char.IsDigit(result[0]))
                result.Insert(0, fallback);

            return result.ToString();
        }

        private static string MakeUnique(string value, HashSet<string> usedNames)
        {
            if (usedNames.Add(value))
                return value;

            var suffix = 2;
            var uniqueName = $"{value}{suffix}";

            while (usedNames.Contains(uniqueName))
            {
                suffix++;
                uniqueName = $"{value}{suffix}";
            }

            usedNames.Add(uniqueName);
            return uniqueName;
        }

        private static string EscapeStringLiteral(string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n");
        }

        private static string GetSolutionRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);

            while (dir is not null && !dir.GetFiles("*.slnx").Any())
                dir = dir.Parent;

            return dir?.FullName
                ?? throw new DirectoryNotFoundException("Không tìm thấy file .slnx.");
        }

        private static string GetProjectDir(string projectName)
        {
            var root = GetSolutionRoot();
            var csproj = Directory
                .EnumerateFiles(root, projectName + ".csproj", SearchOption.AllDirectories)
                .FirstOrDefault()
                ?? throw new FileNotFoundException($"Không tìm thấy project {projectName}.");

            return Path.GetDirectoryName(csproj)!;
        }
    }
}
