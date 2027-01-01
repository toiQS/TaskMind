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
