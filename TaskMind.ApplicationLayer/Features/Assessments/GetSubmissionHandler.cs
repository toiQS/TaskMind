using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Handles retrieval of an individual assessment submission.</summary>
public sealed class GetSubmissionHandler : IRequestHandler<GetSubmissionQuery, ServiceResult<SubmissionDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public GetSubmissionHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Returns the submission when it is visible to the requesting account.</summary>
    public async Task<ServiceResult<SubmissionDto>> Handle(
        GetSubmissionQuery query,
        CancellationToken cancellationToken)
    {
        var accountResult = await AssessmentAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult<SubmissionDto>.Forbidden(accountResult.Message);

        var submission = await _dbContext.Submissions.AsNoTracking()
            .Include(item => item.Answers)
            .SingleOrDefaultAsync(
            item => item.Id == query.SubmissionId,
            cancellationToken);
        if (submission is null)
            return ServiceResult<SubmissionDto>.NotFound("Không tìm thấy bài nộp.");

        var paper = await _dbContext.TestPapers.AsNoTracking()
            .Include(item => item.Questions)
            .SingleOrDefaultAsync(
            item => item.Id == submission.TestPaperId,
            cancellationToken);
        if (paper is null)
            return ServiceResult<SubmissionDto>.NotFound("Không tìm thấy bài kiểm tra.");

        if (submission.UserId != accountResult.Data.UserId &&
            !await AssessmentAuthorization.CanManageOwnerAsync(
                _dbContext, accountResult.Data, paper.OwnerType, paper.OwnerId, cancellationToken))
            return ServiceResult<SubmissionDto>.Forbidden("Bạn không có quyền xem bài nộp này.");

        return ServiceResult<SubmissionDto>.Success(
            AssessmentMappings.ToDto(submission, paper, paper.Questions.ToArray()));
    }
}
