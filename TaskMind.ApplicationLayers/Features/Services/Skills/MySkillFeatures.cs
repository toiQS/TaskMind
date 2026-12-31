using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;
using TaskMind.DomainLayers.Entities;
using TaskMind.DomainLayers.Enums;

namespace TaskMind.ApplicationLayers.Features.Services.Skills;

public sealed record GetMySkillsQuery(int Page, int PageSize) : IRequest<ServiceResult<PageResult<SkillResult>>>;
public sealed record GetMySkillHistoryQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<SkillResult>>>;
public sealed record AddMySkillCommand(Guid SkillId, string? Level) : IRequest<ServiceResult<SkillResult>>;
public sealed record ProposeSkillCommand(string Name, string? Category) : IRequest<ServiceResult<Guid>>;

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
