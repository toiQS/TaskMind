using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Handles the workflow to list the signed-in user's assessment submissions.</summary>
public sealed class ListMySubmissionsHandler :
    IRequestHandler<ListMySubmissionsQuery, ServiceResult<PersonalSubmissionsDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public ListMySubmissionsHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Processes the request to list the signed-in user's assessment submissions.</summary>
    public async Task<ServiceResult<PersonalSubmissionsDto>> Handle(
        ListMySubmissionsQuery query,
        CancellationToken cancellationToken)
    {
        if (!PersonalQueryRules.TryGetPaging(query.Page, query.PageSize, out var skip, out var error))
            return ServiceResult<PersonalSubmissionsDto>.Failure(error);

        var status = query.Status?.Trim().ToLowerInvariant();
        if (status is not null && status is not ("draft" or "submitted" or "graded"))
            return ServiceResult<PersonalSubmissionsDto>.Failure(
                "Status phải là draft, submitted hoặc graded.");

        var accountResult = await PersonalAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult<PersonalSubmissionsDto>.Forbidden(accountResult.Message);

        var submissions = _dbContext.Submissions.AsNoTracking()
            .Where(item => item.UserId == accountResult.Data.UserId);
        submissions = status switch
        {
            "draft" => submissions.Where(item => item.SubmittedAtUtc == null),
            "submitted" => submissions.Where(item => item.SubmittedAtUtc != null && item.Score == null),
            "graded" => submissions.Where(item => item.Score != null),
            _ => submissions
        };

        var totalCount = await submissions.CountAsync(cancellationToken);
        var rows = await (
                from submission in submissions
                join testPaper in _dbContext.TestPapers.AsNoTracking()
                    on submission.TestPaperId equals testPaper.Id
                orderby submission.SubmittedAtUtc descending, submission.Id
                select new PersonalSubmissionDto
                {
                    Id = submission.Id,
                    TestPaperId = testPaper.Id,
                    TestPaperTitle = testPaper.Title,
                    OwnerType = testPaper.OwnerType.ToString(),
                    OwnerId = testPaper.OwnerId,
                    Score = submission.Score,
                    SubmittedAtUtc = submission.SubmittedAtUtc,
                    Status = submission.Score != null
                        ? "Graded"
                        : submission.SubmittedAtUtc != null
                            ? "Submitted"
                            : "Draft"
                })
            .Skip(skip)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return ServiceResult<PersonalSubmissionsDto>.Success(new PersonalSubmissionsDto
        {
            Items = rows,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        });
    }
}
