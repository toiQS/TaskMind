using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Requests a paged list of test papers, optionally filtered by owner.</summary>
public sealed record ListTestPapersQuery(
    TestOwnerType OwnerType,
    Guid OwnerId,
    int Page = 1,
    int PageSize = 20) : IRequest<ServiceResult<PagedAssessmentDto<TestPaperDto>>>;

/// <summary>Handles paged test-paper listing.</summary>
public sealed class ListTestPapersHandler :
    IRequestHandler<ListTestPapersQuery, ServiceResult<PagedAssessmentDto<TestPaperDto>>>
{
    private readonly IApplicationDbContext _dbContext;

    public ListTestPapersHandler(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>Returns the requested page of test papers matching the query.</summary>
    public async Task<ServiceResult<PagedAssessmentDto<TestPaperDto>>> Handle(
        ListTestPapersQuery query,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(query.OwnerType) || query.OwnerId == Guid.Empty)
            return ServiceResult<PagedAssessmentDto<TestPaperDto>>.Failure("Chủ sở hữu bài kiểm tra không hợp lệ.");
        if (!AssessmentQueryRules.TryGetPaging(query.Page, query.PageSize, out var skip, out var error))
            return ServiceResult<PagedAssessmentDto<TestPaperDto>>.Failure(error);
        if (!await AssessmentAuthorization.IsOwnerActiveAsync(
                _dbContext, query.OwnerType, query.OwnerId, cancellationToken))
            return ServiceResult<PagedAssessmentDto<TestPaperDto>>.NotFound("Không tìm thấy đơn vị sở hữu.");

        var papers = _dbContext.TestPapers.AsNoTracking()
            .Where(item => item.OwnerType == query.OwnerType &&
                           item.OwnerId == query.OwnerId &&
                           item.Status == EntityStatus.Active);
        var totalCount = await papers.CountAsync(cancellationToken);
        var items = await papers
            .OrderBy(item => item.Title)
            .ThenBy(item => item.Id)
            .Skip(skip)
            .Take(query.PageSize)
            .Select(item => new TestPaperDto
            {
                Id = item.Id,
                OwnerType = item.OwnerType.ToString(),
                OwnerId = item.OwnerId,
                Title = item.Title,
                Description = item.Description,
                Category = item.Category,
                DurationMinutes = item.DurationMinutes,
                DueAtUtc = item.DueAtUtc,
                QuestionCount = item.Questions.Count,
                Status = item.Status.ToString()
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
