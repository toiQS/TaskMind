// Chạy tại thư mục chứa file .slnx:  dotnet run ApplyVersion.cs
// Thêm Version (optimistic concurrency). Có đoạn không khớp thì không ghi file nào.
#:property PublishAot=false
using System.Text;
using System.Text.RegularExpressions;

const string Entities = "TaskMind.DomainLayers/Entities/";
const string BaseFile = "TaskMind.DomainLayers/Commons/EntityBase.cs";
const string DbFile = "TaskMInd.InfrastructureLayer/Datas/ApplicationDbContext.cs";
const string ProgramFile = "TaskMind.APIs/Program.cs";
const string HandlerFile = "TaskMind.APIs/ConcurrencyExceptionHandler.cs";

var output = new Dictionary<string, string>();
var errors = new List<string>();

if (File.ReadAllText(BaseFile).Contains("long Version"))
{
    Console.WriteLine("Đã áp dụng trước đó.");
    return 1;
}

void Edit(string path, string oldText, string newText)
{
    if (!output.TryGetValue(path, out var text)) text = File.ReadAllText(path);
    var regex = new Regex(string.Join(@"\s+",
        oldText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Regex.Escape)));
    var count = regex.Matches(text).Count;
    if (count != 1) { errors.Add($"{path}: tìm thấy {count} chỗ cho \"{oldText}\""); return; }
    var newLine = text.Contains("\r\n") ? "\r\n" : "\n";
    var replacement = newText.Replace("\r\n", "\n").Replace("\n", newLine);
    output[path] = regex.Replace(text, _ => replacement);
}

// ---------- EntityBase ----------
Edit(BaseFile, "public EntityStatus Status { get; private set; }", """
public EntityStatus Status { get; private set; }

        /// <summary>Tăng mỗi lần lưu thay đổi; dùng để phát hiện người khác đã sửa trước.</summary>
        public long Version { get; private set; } = 1;

        /// <summary>So phiên bản người dùng đã mở với phiên bản hiện tại.</summary>
        public ServiceResult CheckVersion(long expectedVersion) =>
            Version == expectedVersion
                ? ServiceResult.Success()
                : ServiceResult.Conflict("Dữ liệu đã được người khác thay đổi. Hãy tải lại rồi thử lại.");
""");

// ---------- DbContext ----------
Edit(DbFile,
    "foreach (var clrType in entityTypes) modelBuilder.Entity(clrType).Property(nameof(EntityBase.Id)).ValueGeneratedNever();",
    """
foreach (var clrType in entityTypes)
        {
            modelBuilder.Entity(clrType).Property(nameof(EntityBase.Id)).ValueGeneratedNever();
            modelBuilder.Entity(clrType).Property(nameof(EntityBase.Version)).IsConcurrencyToken();
        }
""");
Edit(DbFile, "ChangeTracker.DetectChanges(); var userId = _sessionProvider.GetUserId();", """
ChangeTracker.DetectChanges();
        BumpVersions();
        var userId = _sessionProvider.GetUserId();
""");
Edit(DbFile, "private List<AuditTrail> AddAuditTrails()", """
private void BumpVersions()
    {
        foreach (var entry in ChangeTracker.Entries<EntityBase>().ToList())
        {
            if (entry.State != EntityState.Modified &&
                !(entry.State == EntityState.Unchanged && OwnedDataChanged(entry)))
                continue;

            var version = entry.Property(x => x.Version);
            version.CurrentValue = version.OriginalValue + 1;
        }
    }

    // Profile, Address đổi thì chủ sở hữu cũng đổi phiên bản.
    // Bỏ qua Security để đăng nhập/làm mới token không gây xung đột giả.
    private static bool OwnedDataChanged(EntityEntry entry) =>
        entry.References.Any(reference => reference.TargetEntry is { } target &&
            target.Metadata.IsOwned() && target.Metadata.ClrType != typeof(Security) &&
            (target.State is EntityState.Added or EntityState.Modified || OwnedDataChanged(target)));

    private List<AuditTrail> AddAuditTrails()
""");

// ---------- Nghiệp vụ: gốc phải đổi Version khi luật phụ thuộc nhiều bản ghi con ----------
// Hai admin cùng đổi quan hệ cha - con có thể tạo vòng lặp
Edit(Entities + "Skill.cs", "skill.SetParent(parentSkillId); return ServiceResult.Success();", """
skill.SetParent(parentSkillId);
            MarkUpdated();
            return ServiceResult.Success();
""");
// Hai admin xóa nhau cùng lúc có thể làm trường không còn Admin
Edit(Entities + "School.cs", "var result = member.UpdateStatus(EntityStatus.Deleted);", """
var result = member.UpdateStatus(EntityStatus.Deleted);
            MarkUpdated();
""");
// A yêu cầu B và B yêu cầu A cùng lúc
Edit(Entities + "School.cs", "return subject.AddPrerequisite(required);", """
var result = subject.AddPrerequisite(required);
            if (result.IsSuccess) MarkUpdated();
            return result;
""");
// Xóa thành viên đúng lúc người đó đang được nhận quyền sở hữu
Edit(Entities + "Company.cs", "var result = member.UpdateStatus(EntityStatus.Paused);", """
var result = member.UpdateStatus(EntityStatus.Paused);
            MarkUpdated();
""");
// Hai ứng viên cùng nhận suất cuối
Edit(Entities + "Company.cs", "return a.Respond(accept);", """
var result = a.Respond(accept);
                if (result.IsSuccess && accept) MarkUpdated();
                return result;
""");
// Hai người cùng duyệt suất nhân sự cuối
Edit(Entities + "Project.cs",
    "return offer.Move(ProjectStaffOfferStatus.Submitted, accept ? ProjectStaffOfferStatus.Accepted : ProjectStaffOfferStatus.Rejected);",
    """
var result = offer.Move(ProjectStaffOfferStatus.Submitted,
                accept ? ProjectStaffOfferStatus.Accepted : ProjectStaffOfferStatus.Rejected);
            if (result.IsSuccess) MarkUpdated();
            return result;
""");

// ---------- Nghiệp vụ: bỏ xung đột giả khi nhiều người chỉ thêm bản ghi riêng ----------
Edit(Entities + "Company.cs", "_applications.Add(application); MarkUpdated();", "_applications.Add(application);");
Edit(Entities + "Chat.cs",
    "_messages.Add(Message.Create(Id, accountId, content?.Trim() ?? string.Empty, fileId)); MarkUpdated();",
    "_messages.Add(Message.Create(Id, accountId, content?.Trim() ?? string.Empty, fileId));");
Edit(Entities + "School.cs",
    "MarkUpdated(); return ServiceResult.Success(); } public ServiceResult GradeSubmit(", """
return ServiceResult.Success();
        }

        public ServiceResult GradeSubmit(
""".TrimEnd());

// ---------- API: xung đột khi lưu trả về 409 ----------
Edit(ProgramFile, "builder.Services.AddControllers();", """
builder.Services.AddControllers();
builder.Services.AddExceptionHandler<TaskMind.APIs.ConcurrencyExceptionHandler>();
builder.Services.AddProblemDetails();
""");
Edit(ProgramFile, "app.UseHttpsRedirection();", """
app.UseExceptionHandler();
app.UseHttpsRedirection();
""");

if (errors.Count > 0)
{
    errors.ForEach(Console.WriteLine);
    Console.WriteLine("Chưa ghi file nào.");
    return 1;
}
foreach (var (path, text) in output) File.WriteAllText(path, text, new UTF8Encoding(true));
File.WriteAllText(HandlerFile, """
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.APIs;

/// <summary>Người khác lưu trước giữa lúc đọc và lúc ghi.</summary>
public sealed class ConcurrencyExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DbUpdateConcurrencyException) return false;

        context.Response.StatusCode = StatusCodes.Status409Conflict;
        await context.Response.WriteAsJsonAsync(ApiResponse.FromServiceResult(
            ServiceResult.Conflict("Dữ liệu đã được người khác thay đổi. Hãy tải lại rồi thử lại.")),
            cancellationToken);
        return true;
    }
}
""", new UTF8Encoding(true));
Console.WriteLine($"Đã sửa {output.Count} file, thêm {HandlerFile}.");
return 0;
