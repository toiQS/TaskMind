// Chạy tại thư mục chứa file .slnx:  dotnet run ApplyRecruitment.cs
// Sửa Company.cs. Có đoạn nào không khớp thì không ghi gì.
#:property PublishAot=false
using System.Text;
using System.Text.RegularExpressions;

const string File_ = "TaskMind.DomainLayers/Entities/Company.cs";
var text = File.ReadAllText(File_);
var errors = new List<string>();
var newLine = text.Contains("\r\n") ? "\r\n" : "\n";

void Edit(string oldText, string newText)
{
    var regex = new Regex(string.Join(@"\s+",
        oldText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape)));
    var count = regex.Matches(text).Count;
    if (count != 1) { errors.Add($"Tìm thấy {count} chỗ cho: {oldText.Trim()}"); return; }
    var replacement = newText.Replace("\r\n", "\n").Replace("\n", newLine);
    text = regex.Replace(text, _ => replacement);
}

Edit("public class JobPosting : EntityBase", "public partial class JobPosting : EntityBase");
Edit("public class JobApplication : EntityBase", "public partial class JobApplication : EntityBase");
Edit("public class Interview : EntityBase", "public partial class Interview : EntityBase");
Edit("public static class Recruitment", "public static partial class Recruitment");

Edit("internal ServiceResult Publish() => Move(Progress == JobPostingStatus.Draft, JobPostingStatus.Open);",
    """
    internal ServiceResult Publish()
            {
                var check = CheckTransparency();
                return check.IsSuccess ? Move(Progress == JobPostingStatus.Draft, JobPostingStatus.Open) : check;
            }
    """);

// Bỏ hai cửa chấm đạt/loại không cần lý do cụ thể
Edit("""
    public static ServiceResult RecordInterviewResult(Company company, JobPosting posting, Guid actorUserId,
        Guid applicationId, Guid interviewId, bool passed, string? note, DateTime nowUtc) =>
        IfRecruiter(company, posting, actorUserId,
            () => posting.RecordInterview(applicationId, interviewId, passed, note, nowUtc));
    """, "");
Edit("""
    public static ServiceResult Reject(Company company, JobPosting posting, Guid actorUserId,
        Guid applicationId, string reason) =>
        IfRecruiter(company, posting, actorUserId, () => posting.Reject(applicationId, reason));
    """, "");

if (errors.Count > 0)
{
    errors.ForEach(Console.WriteLine);
    Console.WriteLine("Chưa ghi file nào.");
    return 1;
}
File.WriteAllText(File_, text, new UTF8Encoding(true));
Console.WriteLine("Đã sửa Company.cs.");
return 0;
