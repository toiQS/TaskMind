// Chạy tại thư mục chứa file .slnx, SAU ApplyVersion.cs:  dotnet run ApplyRealtime.cs
// Thêm SignalR báo dữ liệu thay đổi. Có đoạn không khớp thì không ghi file nào.
#:property PublishAot=false
using System.Text;
using System.Text.RegularExpressions;

const string App = "TaskMind.ApplicationLayers/Commons/";
const string DbFile = "TaskMInd.InfrastructureLayer/Datas/ApplicationDbContext.cs";
const string ProgramFile = "TaskMind.APIs/Program.cs";

var output = new Dictionary<string, string>();
var errors = new List<string>();

if (!File.ReadAllText("TaskMind.DomainLayers/Commons/EntityBase.cs").Contains("long Version"))
{
    Console.WriteLine("Hãy chạy ApplyVersion.cs trước.");
    return 1;
}
if (File.Exists(App + "EntityChange.cs"))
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

// ---------- IApplicationDbContext ----------
Edit(App + "IApplicationDbContext.cs", "IModel Model { get; }", """
/// <summary>Lấy và xóa danh sách thay đổi đã lưu, dùng để báo realtime.</summary>
    IReadOnlyCollection<EntityChange> DrainChanges();

    IModel Model { get; }
""");

// ---------- DbContext: ghi nhận thay đổi ----------
Edit(DbFile, "BumpVersions(); var userId", """
BumpVersions();
        StageChanges();
        var userId
""");
Edit(DbFile, "return base.SaveChanges(acceptAllChangesOnSuccess) - trails.Count;", """
var written = base.SaveChanges(acceptAllChangesOnSuccess);
            CommitChanges();
            return written - trails.Count;
""");
Edit(DbFile, "return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken) - trails.Count;", """
var written = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
            CommitChanges();
            return written - trails.Count;
""");
Edit(DbFile, "private void BumpVersions()", """
private readonly List<EntityChange> _staged = new();
    private readonly List<EntityChange> _saved = new();

    public IReadOnlyCollection<EntityChange> DrainChanges()
    {
        var changes = _saved.Distinct().ToList();
        _saved.Clear();
        return changes;
    }

    private void StageChanges()
    {
        _staged.Clear();
        foreach (var entry in ChangeTracker.Entries<EntityBase>())
        {
            var change = ToChange(entry.Entity, entry.State);
            if (change is not null) _staged.Add(change);
        }
    }

    private void CommitChanges()
    {
        _saved.AddRange(_staged);
        _staged.Clear();
    }

    // Bản ghi con báo về gốc, Version để null vì không phải Version của gốc.
    private static EntityChange? ToChange(EntityBase entity, EntityState state)
    {
        var modified = state == EntityState.Modified;
        if (!modified && state != EntityState.Added) return null;

        return entity switch
        {
            Message m when !modified => new("Chat", m.ChatId, null),
            Contract c when modified => new("Contract", c.Id, c.Version),
            ExchangeItem i => new("Contract", i.ContractId, null),
            JobPosting j when modified => new("JobPosting", j.Id, j.Version),
            TestPaper t when modified => new("TestPaper", t.Id, t.Version),
            Question q => new("TestPaper", q.TestPaperId, null),
            Project p when modified => new("Project", p.Id, p.Version),
            ProjectMilestone m => new("Project", m.ProjectId, null),
            ProjectMilestoneRequirement { Milestone: { } m } => new("Project", m.ProjectId, null),
            _ => null
        };
    }

    private void BumpVersions()
""");

// ---------- Program.cs ----------
Edit(ProgramFile, "options.MapInboundClaims = false;", """
options.MapInboundClaims = false;
        // WebSocket không gửi được header Authorization nên token đi qua query string.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                    context.Token = context.Request.Query["access_token"];
                return Task.CompletedTask;
            }
        };
""");
Edit(ProgramFile, "builder.Services.AddAuthorization();", """
builder.Services.AddAuthorization();
builder.Services.AddSignalR();
builder.Services.AddScoped<TaskMind.ApplicationLayers.Commons.RealtimeAccess>();
""");
Edit(ProgramFile, "app.UseAuthorization();", """
app.UseAuthorization();
app.UseMiddleware<TaskMind.APIs.Realtime.ChangeNotificationMiddleware>();
""");
Edit(ProgramFile, "app.MapControllers();", """
app.MapControllers();
app.MapHub<TaskMind.APIs.Realtime.EntityHub>("/hubs/entities");
""");

if (errors.Count > 0)
{
    errors.ForEach(Console.WriteLine);
    Console.WriteLine("Chưa ghi file nào.");
    return 1;
}

output[App + "EntityChange.cs"] = """
namespace TaskMind.ApplicationLayers.Commons;

/// <summary>Version null: có thay đổi bên trong, client tự tải lại.</summary>
public sealed record EntityChange(string Type, Guid Id, long? Version);
""";

output[App + "RealtimeAccess.cs"] = """
using Microsoft.EntityFrameworkCore;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Commons;

/// <summary>Quyền theo dõi thay đổi. Loại không khai báo ở đây thì bị từ chối.</summary>
public sealed class RealtimeAccess(IApplicationDbContext db)
{
    public async Task<bool> CanWatchAsync(Guid userId, string type, Guid id, CancellationToken ct)
    {
        if (!await db.Accounts.AnyAsync(a => a.Id == userId && a.Status == EntityStatus.Active, ct))
            return false;

        var isAdmin = await db.Admins.AnyAsync(a => a.Id == userId, ct);

        return type switch
        {
            "Chat" => await db.ChatMembers.AnyAsync(m =>
                m.ChatId == id && m.AccountId == userId && m.LeftAtUtc == null, ct),

            "Project" =>
                await db.PersonalProjects.AnyAsync(p => p.ProjectId == id && p.Members.Any(m =>
                    m.UserId == userId && m.JoinedAtUtc != null && m.LeftAtUtc == null), ct) ||
                await db.CompanyProjects.AnyAsync(p => p.ProjectId == id && p.Members.Any(m =>
                    m.LeftAt == null && m.CompanyMember.UserId == userId &&
                    m.CompanyMember.Status == EntityStatus.Active), ct),

            "JobPosting" => await db.JobPostings.AnyAsync(j => j.Id == id && db.CompanyMembers.Any(m =>
                m.CompanyId == j.CompanyId && m.UserId == userId && m.Status == EntityStatus.Active), ct),

            "TestPaper" => await db.TestPapers.AnyAsync(t =>
                t.Id == id && (isAdmin || t.AuthorId == userId), ct),

            "Contract" => await CanWatchContractAsync(userId, id, isAdmin, ct),

            _ => false
        };
    }

    private async Task<bool> CanWatchContractAsync(Guid userId, Guid id, bool isAdmin, CancellationToken ct)
    {
        var owned = db.CompanyMembers
            .Where(m => m.UserId == userId && m.Type == CompanyType.Owner && m.Status == EntityStatus.Active)
            .Select(m => m.CompanyId);
        var schools = db.SchoolMembers
            .Where(m => m.UserId == userId && m.Role == SchoolRole.Admin && m.Status == EntityStatus.Active)
            .Select(m => m.SchoolId);

        return
            await db.LaborContracts.AnyAsync(c => c.Id == id &&
                (c.UserId == userId || owned.Contains(c.CompanyId)), ct) ||
            await db.EconomicContracts.AnyAsync(c => c.Id == id &&
                (owned.Contains(c.CompanyAId) || owned.Contains(c.CompanyBId)), ct) ||
            await db.CooperationContracts.AnyAsync(c => c.Id == id &&
                (owned.Contains(c.CompanyAId) || owned.Contains(c.CompanyBId)), ct) ||
            await db.PartnershipContracts.AnyAsync(c => c.Id == id &&
                (owned.Contains(c.CompanyId) || schools.Contains(c.SchoolId)), ct) ||
            await db.PlatformContracts.AnyAsync(c => c.Id == id &&
                (isAdmin || owned.Contains(c.CompanyId)), ct);
    }
}
""";

output["TaskMind.APIs/Realtime/EntityHub.cs"] = """
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TaskMind.ApplicationLayers.Commons;

namespace TaskMind.APIs.Realtime;

[Authorize]
public sealed class EntityHub(RealtimeAccess access) : Hub
{
    public static string Group(string type, Guid id) => $"{type}:{id:N}";

    public async Task Watch(string type, Guid id)
    {
        if (!Guid.TryParse(Context.User?.FindFirst("sub")?.Value, out var userId) ||
            !await access.CanWatchAsync(userId, type, id, Context.ConnectionAborted))
            throw new HubException("Bạn không có quyền theo dõi dữ liệu này.");

        await Groups.AddToGroupAsync(Context.ConnectionId, Group(type, id));
    }

    public Task Unwatch(string type, Guid id) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, Group(type, id));
}

/// <summary>Gửi thông báo sau khi request xử lý xong, lúc transaction đã commit.</summary>
public sealed class ChangeNotificationMiddleware(RequestDelegate next,
    ILogger<ChangeNotificationMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, IApplicationDbContext db,
        IHubContext<EntityHub> hub)
    {
        await next(context);
        if (context.Response.StatusCode >= 400) return;

        foreach (var change in db.DrainChanges())
        {
            try
            {
                await hub.Clients.Group(EntityHub.Group(change.Type, change.Id))
                    .SendAsync("changed", change);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Không gửi được thông báo realtime.");
            }
        }
    }
}
""";

foreach (var (path, text) in output)
{
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, text, new UTF8Encoding(true));
}
Console.WriteLine($"Đã ghi {output.Count} file.");
return 0;
