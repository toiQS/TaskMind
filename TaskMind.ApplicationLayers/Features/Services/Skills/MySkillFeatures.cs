using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Requests;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Entities.AssessmentGroups;
using TaskMind.DomainLayers.Entities.SkillGroups;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Skills;

public sealed record GetMySkillsQuery(int Page, int PageSize) : IRequest<ServiceResult<PageResult<SkillResult>>>;
public sealed record GetMySkillHistoryQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<SkillResult>>>;
public sealed record GetSkillCatalogQuery(string? Search, string? Category, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<SkillResult>>>;
public sealed record AddMySkillCommand(Guid SkillId, string? Level) : IRequest<ServiceResult<SkillResult>>;
public sealed record ProposeSkillCommand(string Name, string? Category) : IRequest<ServiceResult<Guid>>;
public sealed record CreateSkillLevelUpRequestCommand(SkillLevelUpRequestBody Request)
    : IRequest<ServiceResult<Guid>>;
public sealed record LinkSkillAssessmentSubmissionCommand(Guid RequestId, Guid SubmissionId)
    : IRequest<ServiceResult>;
public sealed record ListMySkillLevelUpRequestsQuery(Guid? UserId, int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<SkillLevelRequestSummary>>>;
public sealed record DecideSkillLevelUpRequestCommand(Guid RequestId, bool Approve, string? Reason)
    : IRequest<ServiceResult>;
public sealed record SkillLevelRequestSummary(
    Guid Id, Guid SkillId, string SkillName, string RequestedLevel, string Status, string? DecisionNote);

public sealed class SkillLevelUpRequestHandler(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<CreateSkillLevelUpRequestCommand, ServiceResult<Guid>>,
    IRequestHandler<LinkSkillAssessmentSubmissionCommand, ServiceResult>,
    IRequestHandler<ListMySkillLevelUpRequestsQuery, ServiceResult<PageResult<SkillLevelRequestSummary>>>,
    IRequestHandler<DecideSkillLevelUpRequestCommand, ServiceResult>
{
    public async Task<ServiceResult<Guid>> Handle(CreateSkillLevelUpRequestCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<Guid>.Unauthorized();
        if (session.GetWorkspace()?.Kind != WorkspaceKind.Personal)
            return ServiceResult<Guid>.Forbidden("Chỉ người dùng mới được yêu cầu xét cấp độ kỹ năng.");

        var user = await db.Users.Include(item => item.Skills)
            .SingleOrDefaultAsync(item => item.Id == userId, ct);
        if (user is null || user.Status != EntityStatus.Active)
            return ServiceResult<Guid>.Forbidden("Tài khoản người dùng không hoạt động.");
        var skill = await db.Skills.SingleOrDefaultAsync(item =>
            item.Id == command.Request.SkillId && item.IsApproved && item.Status == EntityStatus.Active, ct);
        if (skill is null) return ServiceResult<Guid>.NotFound("Không tìm thấy kỹ năng đã được duyệt.");

        var currentLevel = user.Skills.SingleOrDefault(item => item.SkillId == skill.Id)?.Level;
        if (await db.SkillLevelUpRequests.AnyAsync(item =>
                item.UserId == userId && item.SkillId == skill.Id &&
                item.Progress == SkillLevelRequestStatus.Pending, ct))
            return ServiceResult<Guid>.Conflict("Đã có yêu cầu đang chờ xét cho kỹ năng này.");

        var created = SkillLevelUpRequest.Create(
            userId, skill.Id, currentLevel, command.Request.Evidence, command.Request.AssessmentSubmissionId);
        if (!created.IsSuccess || created.Data is null)
            return created.IsConflict
                ? ServiceResult<Guid>.Conflict(created.Message)
                : ServiceResult<Guid>.Failure(created.Message);

        if (command.Request.AssessmentSubmissionId is { } submissionId)
        {
            var attempt = await db.TestAttempts.Include(item => item.TestPaper)
                .SingleOrDefaultAsync(item => item.Id == submissionId && item.UserId == userId, ct);
            if (attempt is null || attempt.Progress != AttemptStatus.Graded || attempt.IsPassed != true ||
                attempt.TestPaper.SkillId != skill.Id ||
                attempt.TestPaper.Level != created.Data.RequestedLevel)
                return ServiceResult<Guid>.Failure("Bài đánh giá không đạt hoặc không phù hợp với kỹ năng và cấp yêu cầu.");
        }

        db.SkillLevelUpRequests.Add(created.Data);
        await db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(created.Data.Id, "Đã gửi yêu cầu xét cấp độ kỹ năng.");
    }

    public async Task<ServiceResult> Handle(LinkSkillAssessmentSubmissionCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var request = await db.SkillLevelUpRequests.SingleOrDefaultAsync(
            item => item.Id == command.RequestId && item.UserId == userId, ct);
        if (request is null) return ServiceResult.NotFound("Không tìm thấy yêu cầu xét cấp độ.");

        var attempt = await db.TestAttempts.Include(item => item.TestPaper)
            .SingleOrDefaultAsync(item => item.Id == command.SubmissionId && item.UserId == userId, ct);
        if (attempt is null || attempt.Progress != AttemptStatus.Graded || attempt.IsPassed != true ||
            attempt.TestPaper.SkillId != request.SkillId ||
            attempt.TestPaper.Level != request.RequestedLevel)
            return ServiceResult.Failure("Bài đánh giá không đạt hoặc không phù hợp với kỹ năng và cấp yêu cầu.");

        var result = request.LinkAssessmentSubmission(command.SubmissionId);
        if (!result.IsSuccess) return result;
        await db.SaveChangesAsync(ct);
        return result;
    }

    public async Task<ServiceResult<PageResult<SkillLevelRequestSummary>>> Handle(
        ListMySkillLevelUpRequestsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<SkillLevelRequestSummary>>.Unauthorized();
        var isAdmin = session.GetWorkspace()?.Kind == WorkspaceKind.Admin;
        if (query.UserId is not null && !isAdmin)
            return ServiceResult<PageResult<SkillLevelRequestSummary>>.Forbidden("Chỉ quản trị viên được xem yêu cầu của người dùng khác.");

        var targetUserId = query.UserId ?? userId;
        var source = from request in db.SkillLevelUpRequests.AsNoTracking()
                     join skill in db.Skills.AsNoTracking() on request.SkillId equals skill.Id
                     where request.UserId == targetUserId
                     orderby request.CreateAt descending
                     select new SkillLevelRequestSummary(
                         request.Id,
                         request.SkillId,
                         skill.SkillName,
                         request.RequestedLevel.ToString(),
                         request.Progress.ToString(),
                         request.RejectionReason);

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var total = await source.CountAsync(ct);
        var items = await source.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return ServiceResult<PageResult<SkillLevelRequestSummary>>.Success(new(items, page, size, total));
    }

    public async Task<ServiceResult> Handle(DecideSkillLevelUpRequestCommand command, CancellationToken ct)
    {
        if (session.GetWorkspace()?.Kind != WorkspaceKind.Admin)
            return ServiceResult.Forbidden("Chỉ quản trị viên được xét yêu cầu cấp độ kỹ năng.");

        var request = await db.SkillLevelUpRequests.SingleOrDefaultAsync(item => item.Id == command.RequestId, ct);
        if (request is null) return ServiceResult.NotFound("Không tìm thấy yêu cầu xét cấp độ.");
        if (command.Approve)
        {
            var user = await db.Users.Include(item => item.Skills)
                .SingleOrDefaultAsync(item => item.Id == request.UserId, ct);
            var skill = await db.Skills.SingleOrDefaultAsync(item => item.Id == request.SkillId, ct);
            if (user is null || user.Status != EntityStatus.Active ||
                skill is null || skill.Status != EntityStatus.Active || !skill.IsApproved)
                return ServiceResult.Conflict("Tài khoản hoặc kỹ năng không còn khả dụng.");

            if (request.AssessmentSubmissionId is { } submissionId)
            {
                var attempt = await db.TestAttempts.Include(item => item.TestPaper)
                    .SingleOrDefaultAsync(item => item.Id == submissionId && item.UserId == request.UserId, ct);
                if (attempt is null || attempt.Progress != AttemptStatus.Graded || attempt.IsPassed != true ||
                    attempt.TestPaper.SkillId != request.SkillId ||
                    attempt.TestPaper.Level != request.RequestedLevel)
                    return ServiceResult.Conflict("Minh chứng đánh giá không còn hợp lệ.");
            }

            var currentLevel = user.Skills.SingleOrDefault(item => item.SkillId == request.SkillId)?.Level;
            if (currentLevel is null)
            {
                if (request.CurrentLevel is not null || request.RequestedLevel != SkillLevel.Beginner)
                    return ServiceResult.Conflict("Cấp độ kỹ năng đã thay đổi kể từ khi gửi yêu cầu.");
                var added = user.AddSkill(skill, request.RequestedLevel);
                if (!added.IsSuccess) return added;
            }
            else if (currentLevel is { } current && current.GetRank() < request.RequestedLevel.GetRank())
            {
                if (request.CurrentLevel != current ||
                    current.Next() != request.RequestedLevel)
                    return ServiceResult.Conflict("Cấp độ kỹ năng đã thay đổi kể từ khi gửi yêu cầu.");
                var upgraded = user.UpgradeSkill(request.SkillId);
                if (!upgraded.IsSuccess) return upgraded;
            }
        }

        var decision = request.Decide(command.Approve, command.Reason);
        if (!decision.IsSuccess) return decision;
        await db.SaveChangesAsync(ct);
        return decision;
    }
}

public sealed class GetMySkillsHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    : IRequestHandler<GetMySkillsQuery, ServiceResult<PageResult<SkillResult>>>
{
    public async Task<ServiceResult<PageResult<SkillResult>>> Handle(GetMySkillsQuery query, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<PageResult<SkillResult>>.Unauthorized();

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var source = from mine in db.UserSkills.AsNoTracking()
                     join skill in db.Skills.AsNoTracking() on mine.SkillId equals skill.Id
                     where mine.UserId == userId
                     orderby skill.SkillName
                     select new { skill.Id, skill.SkillName, skill.Category, mine.Level };
        var total = await source.CountAsync(ct);
        var rows = await source.Skip((page - 1) * size).Take(size).ToListAsync(ct);

        return ServiceResult<PageResult<SkillResult>>.Success(new(
            rows.Select(r => new SkillResult(r.Id, r.SkillName, r.Level.ToString(), r.Category.ToString()))
                .ToArray(), page, size, total));
    }
}

/// <summary>Lịch sử là các bài thi đã đạt và đã ghi nhận kết quả.</summary>
public sealed class GetMySkillHistoryHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    : IRequestHandler<GetMySkillHistoryQuery, ServiceResult<PageResult<SkillResult>>>
{
    public async Task<ServiceResult<PageResult<SkillResult>>> Handle(GetMySkillHistoryQuery query,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<PageResult<SkillResult>>.Unauthorized();

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var source = from attempt in db.TestAttempts.AsNoTracking()
                     join paper in db.TestPapers.AsNoTracking() on attempt.TestPaperId equals paper.Id
                     join skill in db.Skills.AsNoTracking() on paper.SkillId equals skill.Id
                     where attempt.UserId == userId && attempt.IsResultApplied && attempt.IsPassed == true
                     orderby attempt.UpdateAt descending
                     select new { skill.Id, skill.SkillName, skill.Category, paper.Level };
        var total = await source.CountAsync(ct);
        var rows = await source.Skip((page - 1) * size).Take(size).ToListAsync(ct);

        return ServiceResult<PageResult<SkillResult>>.Success(new(
            rows.Select(r => new SkillResult(r.Id, r.SkillName, r.Level.ToString(), r.Category.ToString()))
                .ToArray(), page, size, total));
    }
}

public sealed class AddMySkillHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    : IRequestHandler<AddMySkillCommand, ServiceResult<SkillResult>>
{
    public async Task<ServiceResult<SkillResult>> Handle(AddMySkillCommand command, CancellationToken ct)
    {
        // Tự khai chỉ được Beginner; cấp cao hơn phải qua bài thi.
        if (!string.IsNullOrWhiteSpace(command.Level) &&
            !command.Level.Trim().Equals(nameof(SkillLevel.Beginner), StringComparison.OrdinalIgnoreCase))
            return ServiceResult<SkillResult>.Failure("Chỉ tự thêm được cấp Beginner. Hãy làm bài thi để lên cấp.");

        var userId = session.GetUserId();
        var user = await db.Users.Include(u => u.Skills).SingleOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null) return ServiceResult<SkillResult>.Forbidden("Chỉ tài khoản người dùng có kỹ năng.");
        var skill = await db.Skills.SingleOrDefaultAsync(s => s.Id == command.SkillId, ct);
        if (skill is null) return ServiceResult<SkillResult>.NotFound("Không tìm thấy kỹ năng.");

        var added = user.AddSkill(skill);
        if (added.IsConflict) return ServiceResult<SkillResult>.Conflict(added.Message);
        if (!added.IsSuccess) return ServiceResult<SkillResult>.Failure(added.Message);

        await db.SaveChangesAsync(ct);
        return ServiceResult<SkillResult>.Success(new SkillResult(skill.Id, skill.SkillName,
            nameof(SkillLevel.Beginner), skill.Category.ToString()), added.Message);
    }
}

public sealed class ProposeSkillHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    : IRequestHandler<ProposeSkillCommand, ServiceResult<Guid>>
{
    public async Task<ServiceResult<Guid>> Handle(ProposeSkillCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult<Guid>.Unauthorized();
        var name = command.Name?.Trim() ?? string.Empty;
        if (name.Length is 0 or > 100) return ServiceResult<Guid>.Failure("Tên kỹ năng dài từ 1 đến 100 ký tự.");

        var normalized = name.ToUpperInvariant();
        if (await db.Skills.AnyAsync(s => s.NormalizedName == normalized && s.Status != EntityStatus.Deleted, ct))
            return ServiceResult<Guid>.Conflict("Kỹ năng đã tồn tại hoặc đang chờ duyệt.");

        var category = Enum.TryParse<SkillCategory>(command.Category, true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed : SkillCategory.Other;

        var catalog = await db.SkillCatalogs.Include(c => c.Skills).OrderBy(c => c.CreateAt).FirstOrDefaultAsync(ct);
        if (catalog is null) db.SkillCatalogs.Add(catalog = new SkillCatalog());

        var proposed = catalog.Propose(name, category, userId.ToString());
        if (!proposed.IsSuccess) return ServiceResult<Guid>.Failure(proposed.Message);

        await db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(proposed.Data!.Id, "Đã gửi đề xuất, chờ quản trị viên duyệt.");
    }
}

public sealed class SkillCatalogHandlers(IApplicationDbContext db) :
    IRequestHandler<GetSkillCatalogQuery, ServiceResult<PageResult<SkillResult>>>
{
    public async Task<ServiceResult<PageResult<SkillResult>>> Handle(
        GetSkillCatalogQuery query,
        CancellationToken ct)
    {
        SkillCategory? category = null;
        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            if (!Enum.TryParse<SkillCategory>(query.Category, true, out var parsed) || !Enum.IsDefined(parsed))
                return ServiceResult<PageResult<SkillResult>>.Failure("Danh mục kỹ năng không hợp lệ.");
            category = parsed;
        }

        var source = db.Skills.AsNoTracking()
            .Where(skill => skill.IsApproved && skill.Status == EntityStatus.Active);
        var search = query.Search?.Trim();
        if (!string.IsNullOrEmpty(search))
            source = source.Where(skill => skill.SkillName.Contains(search));
        if (category is { } selectedCategory)
            source = source.Where(skill => skill.Category == selectedCategory);

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var total = await source.CountAsync(ct);
        var items = await source.OrderBy(skill => skill.SkillName)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return ServiceResult<PageResult<SkillResult>>.Success(new(
            items.Select(skill => new SkillResult(
                skill.Id, skill.SkillName, string.Empty, skill.Category.ToString())).ToArray(),
            page, size, total));
    }

}
