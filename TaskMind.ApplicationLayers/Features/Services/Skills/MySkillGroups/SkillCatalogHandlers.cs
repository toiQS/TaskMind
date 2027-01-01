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
