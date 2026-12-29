// Chạy tại thư mục chứa file .slnx:  dotnet run ApplyCompanyRoles.cs
// Thay CompanyType.Admin/HR/PM (không còn tồn tại) bằng quyền theo phòng ban. Có đoạn không khớp thì không ghi gì.
#:property PublishAot=false
using System.Text;
using System.Text.RegularExpressions;

const string Dir = "TaskMind.DomainLayers/Entities/";
var output = new Dictionary<string, string>();
var errors = new List<string>();

void Edit(string file, string oldText, string newText)
{
    var path = Dir + file;
    if (!output.TryGetValue(path, out var text)) text = File.ReadAllText(path);
    var regex = new Regex(string.Join(@"\s+",
        oldText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape)));
    var count = regex.Matches(text).Count;
    if (count != 1) { errors.Add($"{file}: tìm thấy {count} chỗ cho \"{oldText}\""); return; }
    output[path] = regex.Replace(text, _ => newText);
}

const string Hr = "CompanyType.Owner, CompanyType.Admin, CompanyType.HR)";
const string Pm = "CompanyType.Owner, CompanyType.Admin, CompanyType.PM)";

Edit("Collaboration.cs", "client.HasRole(userId, " + Pm, "client.CanManageProjects(userId)");
Edit("Collaboration.cs", "company.HasRole(userId, " + Hr, "company.CanManageHr(userId)");
Edit("ContractOperations.cs", "company.HasRole(userId, " + Hr, "company.CanRecruit(userId)");
Edit("ContractOperations.cs", "company.HasRole(userId, " + Pm, "company.CanManageProjects(userId)");
Edit("Contract.cs", "company.HasRole(userId, " + Hr, "company.CanDraftLaborContract(userId)");

if (errors.Count > 0)
{
    errors.ForEach(Console.WriteLine);
    Console.WriteLine("Chưa ghi file nào.");
    return 1;
}
foreach (var (path, text) in output) File.WriteAllText(path, text, new UTF8Encoding(true));
Console.WriteLine($"Đã sửa {output.Count} file.");
return 0;
