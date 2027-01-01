using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities.AccountGroups;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Admins;

public sealed record SkillProposalItemDto(Guid Id, string Name, string Category, string Status, string SuggestedBy);
public sealed record TestPaperItem(Guid Id, string Title, Guid SkillId, string Level, int QuestionCount, bool IsApproved);
public sealed record ReportItem(Guid TargetId, Guid ReportId, string Reason, string Detail, Guid ReporterUserId);
public sealed record ChatItem(Guid Id, string Kind, string Name, int MemberCount, bool IsClosed);
public enum SkillAction { Update, Activate, Deactivate, Link, Unlink, SetParent }

public sealed record ListSkillProposalsQuery(string? Status, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<SkillProposalItemDto>>>;
public sealed record DecideSkillProposalCommand(Guid SkillId, bool Approve, string? Reason) : IRequest<ServiceResult>;
public sealed record CreateAdminSkillCommand(string Name, SkillCategory Category) : IRequest<ServiceResult<Guid>>;
public sealed record ManageSkillCommand(Guid SkillId, SkillAction Action, string? Name = null,
    SkillCategory Category = SkillCategory.Other, Guid? OtherSkillId = null) : IRequest<ServiceResult>;
public sealed record ListPendingTestsQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<TestPaperItem>>>;
public sealed record DecideTestCommand(Guid TestPaperId, bool Approve) : IRequest<ServiceResult>;
public sealed record GradeAnswerCommand(Guid AttemptId, Guid QuestionId, decimal Score) : IRequest<ServiceResult>;
public sealed record ListJobReportsQuery(int Page, int PageSize) : IRequest<ServiceResult<PageResult<ReportItem>>>;
public sealed record ResolveJobReportCommand(Guid JobPostingId, Guid ReportId, bool Upheld, string Note, bool TakeDown)
    : IRequest<ServiceResult>;
public sealed record ListProjectReportsQuery(int Page, int PageSize) : IRequest<ServiceResult<PageResult<ReportItem>>>;
public sealed record ResolveProjectReportCommand(Guid PublicationId, Guid ReportId, bool Upheld)
    : IRequest<ServiceResult>;
public sealed record ListAdminChatGroupsQuery(string? Search, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<ChatItem>>>;
public sealed record CloseChatCommand(Guid ChatId) : IRequest<ServiceResult>;

public sealed class AdminModerationHandlers(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<ListSkillProposalsQuery, ServiceResult<PageResult<SkillProposalItemDto>>>,
    IRequestHandler<DecideSkillProposalCommand, ServiceResult>,
    IRequestHandler<CreateAdminSkillCommand, ServiceResult<Guid>>,
    IRequestHandler<ManageSkillCommand, ServiceResult>,
    IRequestHandler<ListPendingTestsQuery, ServiceResult<PageResult<TestPaperItem>>>,
    IRequestHandler<DecideTestCommand, ServiceResult>,
    IRequestHandler<GradeAnswerCommand, ServiceResult>,
    IRequestHandler<ListJobReportsQuery, ServiceResult<PageResult<ReportItem>>>,
    IRequestHandler<ResolveJobReportCommand, ServiceResult>,
    IRequestHandler<ListProjectReportsQuery, ServiceResult<PageResult<ReportItem>>>,
    IRequestHandler<ResolveProjectReportCommand, ServiceResult>,
    IRequestHandler<ListAdminChatGroupsQuery, ServiceResult<PageResult<ChatItem>>>,
    IRequestHandler<CloseChatCommand, ServiceResult>
{
    private Task<SkillCatalog?> LoadCatalog(CancellationToken ct) => db.SkillCatalogs
        .Include(c => c.Skills).ThenInclude(s => s.RelatedSkills)
        .OrderBy(c => c.CreateAt).AsSplitQuery().FirstOrDefaultAsync(ct);

    // Status: Pending (mặc định), Approved, Rejected.
    public Task<ServiceResult<PageResult<SkillProposalItemDto>>> Handle(ListSkillProposalsQuery q,
        CancellationToken ct) => db.Read(session, () =>
    {
        var status = q.Status?.ToLowerInvariant();
        var source = db.Skills.AsNoTracking().Where(s => s.SuggestedBy != "");
        source = status switch
        {
            "approved" => source.Where(s => s.IsApproved),
            "rejected" => source.Where(s => !s.IsApproved && s.Status == EntityStatus.Deleted),
            _ => source.Where(s => !s.IsApproved && s.Status == EntityStatus.Active)
        };
        return source.OrderBy(s => s.CreateAt).ToPage(q.Page, q.PageSize,
            s => new SkillProposalItemDto(s.Id, s.SkillName, s.Category.ToString(),
                s.IsApproved ? "Approved" : s.Status == EntityStatus.Deleted ? "Rejected" : "Pending",
                s.SuggestedBy), ct);
    }, ct);

    public Task<ServiceResult> Handle(DecideSkillProposalCommand c, CancellationToken ct) =>
        db.Write(session, async admin =>
        {
            if (!c.Approve && string.IsNullOrWhiteSpace(c.Reason))
                return ServiceResult.Failure("Phải nêu lý do từ chối.");
            if (await LoadCatalog(ct) is not { } catalog) return AdminSupport.Missing();
            var result = c.Approve ? admin.ApproveSkill(catalog, c.SkillId) : admin.RejectSkill(catalog, c.SkillId);
            // Skill không lưu lý do nên báo cho người đề xuất qua thông báo.
            var skill = catalog.Skills.FirstOrDefault(s => s.Id == c.SkillId);
            if (result.IsSuccess && Guid.TryParse(skill?.SuggestedBy, out var userId))
            {
                var note = Notification.Create(userId,
                    c.Approve ? "Đề xuất kỹ năng được duyệt" : "Đề xuất kỹ năng bị từ chối",
                    c.Approve ? skill!.SkillName : $"{skill!.SkillName}: {c.Reason}");
                if (note.IsSuccess) db.Notifications.Add(note.Data!);
            }
            return result;
        }, ct);

    public Task<ServiceResult<Guid>> Handle(CreateAdminSkillCommand c, CancellationToken ct) =>
        db.WriteData<Guid>(session, async admin =>
        {
            var catalog = await LoadCatalog(ct);
            if (catalog is null) db.SkillCatalogs.Add(catalog = new SkillCatalog());
            var created = admin.CreateSkill(catalog, c.Name, c.Category);
            return created.IsSuccess
                ? ServiceResult<Guid>.Success(created.Data!.Id)
                : AdminSupport.Fail<Guid>(created.Status, created.Message);
        }, ct);

    public Task<ServiceResult> Handle(ManageSkillCommand c, CancellationToken ct) =>
        db.Write(session, async admin =>
        {
            if (await LoadCatalog(ct) is not { } catalog) return AdminSupport.Missing();
            return c.Action switch
            {
                SkillAction.Update => admin.UpdateSkill(catalog, c.SkillId, c.Name!, c.Category),
                SkillAction.Activate => admin.ActivateSkill(catalog, c.SkillId),
                SkillAction.Deactivate => admin.DeactivateSkill(catalog, c.SkillId),
                SkillAction.Link => admin.LinkSkills(catalog, c.SkillId, c.OtherSkillId ?? Guid.Empty),
                SkillAction.Unlink => admin.UnlinkSkills(catalog, c.SkillId, c.OtherSkillId ?? Guid.Empty),
                _ => admin.SetParentSkill(catalog, c.SkillId, c.OtherSkillId)
            };
        }, ct);

    public Task<ServiceResult<PageResult<TestPaperItem>>> Handle(ListPendingTestsQuery q, CancellationToken ct) =>
        db.Read(session, () => db.TestPapers.AsNoTracking().Include(t => t.Questions)
            .Where(t => !t.IsApproved && t.Status == EntityStatus.Active)
            .OrderBy(t => t.CreateAt).ToPage(q.Page, q.PageSize,
                t => new TestPaperItem(t.Id, t.Title, t.SkillId, t.Level.ToString(), t.Questions.Count,
                    t.IsApproved), ct), ct);

    public Task<ServiceResult> Handle(DecideTestCommand c, CancellationToken ct) =>
        db.Write(session, async admin =>
        {
            var paper = await db.TestPapers.Include(t => t.Questions)
                .SingleOrDefaultAsync(t => t.Id == c.TestPaperId, ct);
            if (paper is null) return AdminSupport.Missing();
            return c.Approve ? admin.ApproveTest(paper) : admin.RejectTest(paper);
        }, ct);

    // Bài thi thuộc khóa đào tạo công ty do Trainer chấm, admin không chấm.
    public Task<ServiceResult> Handle(GradeAnswerCommand c, CancellationToken ct) =>
        db.Write(session, async admin =>
        {
            var attempt = await db.TestAttempts
                .Include(a => a.Answers)
                .Include(a => a.TestPaper).ThenInclude(t => t.Questions)
                .SingleOrDefaultAsync(a => a.Id == c.AttemptId &&
                    EF.Property<Guid?>(a, "EnrollmentId") == null, ct);
            if (attempt is null) return AdminSupport.Missing();
            var result = admin.GradeAnswer(attempt, c.QuestionId, c.Score);
            if (!result.IsSuccess || attempt.Progress != AttemptStatus.Graded) return result;
            var user = await db.Users.Include(u => u.Skills).SingleOrDefaultAsync(u => u.Id == attempt.UserId, ct);
            return user is null ? AdminSupport.Missing() : user.ApplyTestResult(attempt);
        }, ct);

    public Task<ServiceResult<PageResult<ReportItem>>> Handle(ListJobReportsQuery q, CancellationToken ct) =>
        db.Read(session, () => db.JobPostings.AsNoTracking().SelectMany(j => j.Reports)
            .Where(r => r.Progress == JobReportStatus.Pending).OrderBy(r => r.CreateAt)
            .ToPage(q.Page, q.PageSize, r => new ReportItem(r.JobPostingId, r.Id, r.Reason.ToString(),
                r.Detail, r.ReporterUserId), ct), ct);

    public Task<ServiceResult> Handle(ResolveJobReportCommand c, CancellationToken ct) =>
        db.Write(session, async admin =>
        {
            var posting = await db.JobPostings.Include(j => j.Reports)
                .SingleOrDefaultAsync(j => j.Id == c.JobPostingId, ct);
            return posting is null ? AdminSupport.Missing()
                : posting.ResolveReport(admin, c.ReportId, c.Upheld, c.Note, c.TakeDown);
        }, ct);

    public Task<ServiceResult<PageResult<ReportItem>>> Handle(ListProjectReportsQuery q, CancellationToken ct) =>
        db.Read(session, () => db.ProjectReports.AsNoTracking()
            .Where(r => r.IsUpheld == null).OrderBy(r => r.CreateAt)
            .ToPage(q.Page, q.PageSize, r => new ReportItem(r.PublicationId, r.Id, r.Reason.ToString(),
                r.Detail, r.ReporterUserId), ct), ct);

    public Task<ServiceResult> Handle(ResolveProjectReportCommand c, CancellationToken ct) =>
        db.Write(session, async admin =>
        {
            var publication = await db.ProjectPublications.Include(p => p.Reports)
                .SingleOrDefaultAsync(p => p.Id == c.PublicationId, ct);
            return publication is null ? AdminSupport.Missing()
                : publication.ResolveReport(admin, c.ReportId, c.Upheld);
        }, ct);

    // Chỉ trả thông tin quản lý, không trả nội dung tin nhắn.
    public Task<ServiceResult<PageResult<ChatItem>>> Handle(ListAdminChatGroupsQuery q, CancellationToken ct) =>
        db.Read(session, () =>
        {
            var source = db.Chats.AsNoTracking().Include(c => c.Members).AsQueryable();
            if (q.Search?.Trim().ToLower() is { Length: > 0 } text)
                source = source.Where(c => c.Name.ToLower().Contains(text));
            return source.OrderByDescending(c => c.CreateAt).ToPage(q.Page, q.PageSize,
                c => new ChatItem(c.Id, c.Kind.ToString(), c.Name, c.MemberIds.Count, c.IsClosed), ct);
        }, ct);

    public Task<ServiceResult> Handle(CloseChatCommand c, CancellationToken ct) =>
        db.Write(session, async admin => await db.Chats.SingleOrDefaultAsync(x => x.Id == c.ChatId, ct) is { } chat
            ? admin.CloseChat(chat)
            : AdminSupport.Missing(), ct);
}
