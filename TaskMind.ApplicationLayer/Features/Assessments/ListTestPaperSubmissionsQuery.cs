using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Requests a page of submissions for a test paper.</summary>
public sealed record ListTestPaperSubmissionsQuery(
    Guid TestPaperId,
    string? Status = null,
    int Page = 1,
    int PageSize = 20) : IRequest<ServiceResult<PagedAssessmentDto<AssessmentSubmissionSummaryDto>>>;

/// <summary>Handles paged listing of submissions for a test paper.</summary>
public sealed class ListTestPaperSubmissionsHandler :
    IRequestHandler<ListTestPaperSubmissionsQuery, ServiceResult<PagedAssessmentDto<AssessmentSubmissionSummaryDto>>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public ListTestPaperSubmissionsHandler(
        IApplicationDbContext dbContext,
        ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Returns the requested page of submissions after checking access to the test paper.</summary>
    public async Task<ServiceResult<PagedAssessmentDto<AssessmentSubmissionSummaryDto>>> Handle(
        ListTestPaperSubmissionsQuery query,
        CancellationToken cancellationToken)
    {
        if (!AssessmentQueryRules.TryGetPaging(query.Page, query.PageSize, out var skip, out var error))
            return ServiceResult<PagedAssessmentDto<AssessmentSubmissionSummaryDto>>.Failure(error);

        var status = query.Status?.Trim().ToLowerInvariant();
        if (status is not null && status is not ("draft" or "submitted" or "graded"))
            return ServiceResult<PagedAssessmentDto<AssessmentSubmissionSummaryDto>>.Failure(
                "Status phải là draft, submitted hoặc graded.");

        var paper = await _dbContext.TestPapers.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == query.TestPaperId && item.Status == EntityStatus.Active,
            cancellationToken);
        if (paper is null)
            return ServiceResult<PagedAssessmentDto<AssessmentSubmissionSummaryDto>>.NotFound(
                "Không tìm thấy bài kiểm tra.");

        var accountResult = await AssessmentAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult<PagedAssessmentDto<AssessmentSubmissionSummaryDto>>.Forbidden(
                accountResult.Message);
        if (!await AssessmentAuthorization.CanManageOwnerAsync(
                _dbContext, accountResult.Data, paper.OwnerType, paper.OwnerId, cancellationToken))
            return ServiceResult<PagedAssessmentDto<AssessmentSubmissionSummaryDto>>.Forbidden(
                "Bạn không có quyền xem bài nộp của bài kiểm tra này.");

        var submissions = _dbContext.Submissions.AsNoTracking()
            .Where(item => item.TestPaperId == paper.Id);
        submissions = status switch
        {
            "draft" => submissions.Where(item => item.SubmittedAtUtc == null),
            "submitted" => submissions.Where(item => item.SubmittedAtUtc != null && item.Score == null),
            "graded" => submissions.Where(item => item.Score != null),
            _ => submissions
        };

        var totalCount = await submissions.CountAsync(cancellationToken);
        var items = await submissions
            .OrderByDescending(item => item.SubmittedAtUtc)
            .ThenBy(item => item.Id)
            .Skip(skip)
            .Take(query.PageSize)
            .Select(item => new AssessmentSubmissionSummaryDto
            {
                Id = item.Id,
                UserId = item.UserId,
                Score = item.Score,
                SubmittedAtUtc = item.SubmittedAtUtc,
                Status = item.Score != null
                    ? "Graded"
                    : item.SubmittedAtUtc != null
                        ? "Submitted"
                        : "Draft"
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<PagedAssessmentDto<AssessmentSubmissionSummaryDto>>.Success(
            new PagedAssessmentDto<AssessmentSubmissionSummaryDto>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount
            });
    }
}
