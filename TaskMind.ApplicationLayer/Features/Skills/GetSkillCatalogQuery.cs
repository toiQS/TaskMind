using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Skills.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Skills;

/// <summary>Criteria for retrieving the approved skill catalog.</summary>
public sealed record GetSkillCatalogQuery(
    string? Keyword = null,
    string? Category = null,
    int Page = 1,
    int PageSize = 20) : IRequest<ServiceResult<PagedResultDto<SkillCatalogItemDto>>>;

/// <summary>Handles the workflow to browse the approved skill catalog.</summary>
public sealed class GetSkillCatalogHandler :
    IRequestHandler<GetSkillCatalogQuery, ServiceResult<PagedResultDto<SkillCatalogItemDto>>>
{
    private readonly IApplicationDbContext _dbContext;

    public GetSkillCatalogHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>Processes the request to browse the approved skill catalog.</summary>
    public async Task<ServiceResult<PagedResultDto<SkillCatalogItemDto>>> Handle(
        GetSkillCatalogQuery query,
        CancellationToken cancellationToken)
    {
        if (query.Page < 1 || query.PageSize is < 1 or > 100)
            return ServiceResult<PagedResultDto<SkillCatalogItemDto>>.Failure(
                "Page phải từ 1 trở lên và PageSize phải từ 1 đến 100.");
        var skip = ((long)query.Page - 1) * query.PageSize;
        if (skip > int.MaxValue)
            return ServiceResult<PagedResultDto<SkillCatalogItemDto>>.Failure("Page vượt quá giới hạn hỗ trợ.");

        SkillCategory? category = null;
        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            if (!Enum.TryParse<SkillCategory>(query.Category.Trim(), ignoreCase: true, out var parsedCategory) ||
                !Enum.IsDefined(parsedCategory) ||
                !string.Equals(
                    Enum.GetName(parsedCategory),
                    query.Category.Trim(),
                    StringComparison.OrdinalIgnoreCase))
                return ServiceResult<PagedResultDto<SkillCatalogItemDto>>.Failure("Danh mục kỹ năng không hợp lệ.");
            category = parsedCategory;
        }

        var skills = _dbContext.Skills
            .AsNoTracking()
            .Where(skill => skill.IsApproved && skill.Status == EntityStatus.Active);
        if (category.HasValue)
            skills = skills.Where(skill => skill.Category == category.Value);
        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var keyword = query.Keyword.Trim().ToUpperInvariant();
            skills = skills.Where(skill => skill.SkillName.ToUpper().Contains(keyword));
        }

        var totalCount = await skills.CountAsync(cancellationToken);
        var skillsOnPage = await skills
            .Include(skill => skill.RelatedSkills)
            .OrderBy(skill => skill.NormalizedName)
            .ThenBy(skill => skill.Id)
            .Skip((int)skip)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);
        var items = skillsOnPage.Select(skill => new SkillCatalogItemDto
        {
            Id = skill.Id,
            Name = skill.SkillName,
            Category = skill.Category.ToString(),
            RelatedSkillIds = skill.RelatedSkillIds.ToArray()
        }).ToArray();

        return ServiceResult<PagedResultDto<SkillCatalogItemDto>>.Success(
            new PagedResultDto<SkillCatalogItemDto>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            });
    }
}
