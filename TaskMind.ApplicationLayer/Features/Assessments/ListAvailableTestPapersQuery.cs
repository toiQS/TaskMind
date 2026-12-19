using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Requests a page of active papers that signed-in learners may take.</summary>
public sealed record ListAvailableTestPapersQuery(
    int Page = 1,
    int PageSize = 20,
    string? Category = null) : IRequest<ServiceResult<PagedAssessmentDto<TestPaperDto>>>;

/// <summary>Lists active papers belonging to active organizations.</summary>
public sealed class ListAvailableTestPapersHandler :
    IRequestHandler<ListAvailableTestPapersQuery, ServiceResult<PagedAssessmentDto<TestPaperDto>>>
{
    private readonly IApplicationDbContext _dbContext;

    public ListAvailableTestPapersHandler(IApplicationDbContext dbContext) =>
        _dbContext = dbContext;

    public async Task<ServiceResult<PagedAssessmentDto<TestPaperDto>>> Handle(
        ListAvailableTestPapersQuery query,
        CancellationToken cancellationToken)
    {
        if (!AssessmentQueryRules.TryGetPaging(query.Page, query.PageSize, out var skip, out var error))
            return ServiceResult<PagedAssessmentDto<TestPaperDto>>.Failure(error);

        var papers = _dbContext.TestPapers.AsNoTracking().Where(paper =>
            paper.Status == EntityStatus.Active &&
            (paper.DueAtUtc == null || paper.DueAtUtc > DateTimeOffset.UtcNow) &&
            ((paper.OwnerType == TestOwnerType.Company &&
              _dbContext.Companies.Any(company =>
                  company.Id == paper.OwnerId &&
                  company.IsVerified &&
                  company.Status == EntityStatus.Active)) ||
             (paper.OwnerType == TestOwnerType.School &&
              _dbContext.Schools.Any(school =>
                  school.Id == paper.OwnerId &&
                  school.IsVerified &&
                  school.Status == EntityStatus.Active)) ||
             (paper.OwnerType == TestOwnerType.Platform &&
              _dbContext.Admins.Any(admin =>
                  admin.Id == paper.OwnerId &&
                  admin.IsVerified &&
                  admin.Status == EntityStatus.Active))));
        if (!string.IsNullOrWhiteSpace(query.Category))
            papers = papers.Where(paper => paper.Category == query.Category.Trim());

        var totalCount = await papers.CountAsync(cancellationToken);
        var items = await papers
            .OrderBy(paper => paper.Title)
            .ThenBy(paper => paper.Id)
            .Skip(skip)
            .Take(query.PageSize)
            .Select(paper => new TestPaperDto
            {
                Id = paper.Id,
                OwnerType = paper.OwnerType.ToString(),
                OwnerId = paper.OwnerId,
                Title = paper.Title,
                Description = paper.Description,
                Category = paper.Category,
                DurationMinutes = paper.DurationMinutes,
                DueAtUtc = paper.DueAtUtc,
                QuestionCount = paper.Questions.Count,
                Status = paper.Status.ToString()
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<PagedAssessmentDto<TestPaperDto>>.Success(
            new PagedAssessmentDto<TestPaperDto>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            });
    }
}
