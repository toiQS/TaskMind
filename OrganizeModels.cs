// Chạy tại thư mục chứa file .slnx:  dotnet run OrganizeModels.cs
// Gom Models vào Requests / Results / Dtos. Nên commit git trước khi chạy.
#:property PublishAot=false
#:package Microsoft.CodeAnalysis.CSharp@4.14.0
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

const string Project = "TaskMind.ApplicationLayers";
const string RootNs = "TaskMind.ApplicationLayers.Models";
string[] kinds = ["Requests", "Results", "Dtos"];
var models = Path.Combine(Project, "Models");

if (!Directory.Exists(models)) return Fail($"Không thấy thư mục {models}.");

var sources = Directory.GetFiles(models, "*.cs", SearchOption.AllDirectories)
    .Where(f => !kinds.Contains(Path.GetRelativePath(models, f).Split(Path.DirectorySeparatorChar)[0]))
    .Order(StringComparer.Ordinal).ToList();
if (sources.Count == 0) return Fail("Không còn file nào cần gom.");

var types = new List<(string Kind, string Area, string Name, string Code, List<string> Usings)>();
foreach (var file in sources)
{
    var text = File.ReadAllText(file).Replace("\r\n", "\n")
        // Kiểu không tồn tại trong Domain
        .Replace("TaskMind.DomainLayer.TaskMind.Domain.Entities.RevisionFileEntryInput",
                 "TaskMind.DomainLayers.Entities.RevisionFile");
    var root = CSharpSyntaxTree.ParseText(text).GetCompilationUnitRoot();
    var usings = root.DescendantNodes().OfType<UsingDirectiveSyntax>()
        .Select(u => u.ToString())
        .Where(u => !u.Contains(".Models.")).ToList();

    var parts = Path.GetRelativePath(models, file).Split(Path.DirectorySeparatorChar);
    var area = parts.Length > 1 ? parts[0] : "Common";

    var members = root.DescendantNodes()
        .OfType<MemberDeclarationSyntax>()
        .Where(m => m is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax
                    && m.Parent is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax);
    foreach (var m in members)
    {
        var name = m is BaseTypeDeclarationSyntax t ? t.Identifier.Text
            : ((DelegateDeclarationSyntax)m).Identifier.Text;
        var kind = name.EndsWith("Request") ? "Requests"
            : name.EndsWith("Result") || name.EndsWith("Response") ? "Results"
            : "Dtos";
        types.Add((kind, area, name, Dedent(m.ToFullString()), usings));
    }
}

var duplicates = types.GroupBy(t => (t.Name, Generic: t.Code.Contains($"{t.Name}<")))
    .Where(g => g.Count() > 1).Select(g => g.Key.Name).ToList();
if (duplicates.Count > 0) return Fail("Trùng tên kiểu: " + string.Join(", ", duplicates));

var output = new Dictionary<string, string>();
foreach (var group in types.GroupBy(t => (t.Kind, t.Area)))
{
    var (kind, area) = group.Key;
    var single = area.EndsWith("ies") ? area[..^3] + "y" : area.TrimEnd('s');
    var sb = new StringBuilder();

    var usings = group.SelectMany(t => t.Usings)
        .Concat(kinds.Where(k => k != kind && types.Any(t => t.Kind == k))
            .Select(k => $"using {RootNs}.{k};"))
        .Distinct().Order().ToList();
    foreach (var u in usings) sb.AppendLine(u);
    if (usings.Count > 0) sb.AppendLine();
    sb.AppendLine($"namespace {RootNs}.{kind};").AppendLine();

    foreach (var region in group.GroupBy(t => Prefix(t.Name)).OrderBy(g => g.Key))
    {
        sb.AppendLine($"#region {region.Key}");
        sb.AppendLine(string.Join("\n\n", region.Select(t => t.Code)));
        sb.AppendLine("#endregion").AppendLine();
    }
    output[Path.Combine(models, kind, $"{single}{kind}.cs")] = sb.ToString().TrimEnd() + "\n";
}

// Cập nhật using cũ trên toàn solution
var oldUsing = new Regex(
    @"^(?<global>global\s+)?using\s+TaskMind\.ApplicationLayers?\.Models\.\w+\s*;[ \t]*\r?\n", RegexOptions.Multiline);
var updated = new Dictionary<string, string>();
foreach (var file in Directory.GetFiles(".", "*.cs", SearchOption.AllDirectories))
{
    var full = Path.GetFullPath(file);
    if (sources.Any(s => Path.GetFullPath(s) == full) ||
        file.Split(Path.DirectorySeparatorChar).Any(p => p is "bin" or "obj")) continue;
    var text = File.ReadAllText(file);
    var first = oldUsing.Match(text);
    if (!first.Success) continue;
    var newLine = text.Contains("\r\n") ? "\r\n" : "\n";
    var replacement = string.Concat(kinds.Where(k => types.Any(t => t.Kind == k))
        .Select(k => $"{first.Groups["global"].Value}using {RootNs}.{k};{newLine}"));
    var done = false;
    updated[file] = oldUsing.Replace(text, _ => { var r = done ? "" : replacement; done = true; return r; });
}

// Ghi file mới trước, xóa file cũ sau
foreach (var (path, content) in output.Concat(updated))
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, content, new UTF8Encoding(true));
}
foreach (var file in sources) File.Delete(file);
foreach (var dir in Directory.GetDirectories(models))
    if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);

// Folder Include chỉ cần cho thư mục rỗng
var csproj = Path.Combine(Project, $"{Project}.csproj");
if (File.Exists(csproj))
    File.WriteAllText(csproj, Regex.Replace(File.ReadAllText(csproj),
        @"[ \t]*<Folder Include=""Models\\(Dtos|Results|Requests)\\"" />\r?\n", ""));

Console.WriteLine($"Đã gom {types.Count} kiểu từ {sources.Count} file thành {output.Count} file; sửa using ở {updated.Count} file.");
foreach (var g in types.GroupBy(t => t.Kind)) Console.WriteLine($"  {g.Key}: {g.Count()}");
return 0;

static int Fail(string message)
{
    Console.WriteLine(message + " Chưa thay đổi gì.");
    return 1;
}

static string Prefix(string name) => Regex.Match(name, "^[A-Z][a-z0-9]*").Value;

static string Dedent(string code)
{
    var lines = code.Split('\n').SkipWhile(string.IsNullOrWhiteSpace).ToList();
    var indent = lines.Where(l => l.Trim().Length > 0).Min(l => l.Length - l.TrimStart().Length);
    return string.Join("\n", lines.Select(l => l.Length >= indent ? l[indent..] : "")).TrimEnd();
}
