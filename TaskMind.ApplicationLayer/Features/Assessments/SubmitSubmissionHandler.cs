using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Handles final submission of assessment attempts.</summary>
public sealed class SubmitSubmissionHandler :
    IRequestHandler<SubmitSubmissionCommand, ServiceResult<SubmissionDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public SubmitSubmissionHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Marks the owned submission as submitted and returns its updated details.</summary>
    public async Task<ServiceResult<SubmissionDto>> Handle(
        SubmitSubmissionCommand command,
        CancellationToken cancellationToken)
    {
        var accountResult = await AssessmentAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult<SubmissionDto>.Forbidden(accountResult.Message);
        if (!accountResult.Data.UserId.HasValue)
            return ServiceResult<SubmissionDto>.Forbidden("Tài khoản này không được liên kết với một hồ sơ User.");

        var submission = await _dbContext.Submissions.Include(item => item.Answers).SingleOrDefaultAsync(
            item => item.Id == command.SubmissionId &&
                    item.UserId == accountResult.Data.UserId.Value,
            cancellationToken);
        if (submission is null)
            return ServiceResult<SubmissionDto>.NotFound("Không tìm thấy bài nộp của bạn.");

        var paper = await _dbContext.TestPapers.Include(item => item.Questions)
            .SingleOrDefaultAsync(item => item.Id == submission.TestPaperId, cancellationToken);
        if (paper is null)
            return ServiceResult<SubmissionDto>.NotFound("Không tìm thấy bài kiểm tra.");
        var result = submission.Submit(paper);
        if (!result.IsSuccess)
            return ServiceResult<SubmissionDto>.Failure(result.Message);

        var title = paper.Title;
        var response = AssessmentMappings.ToDto(submission, title);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<SubmissionDto>.Failure(
                "Bài nộp vừa được cập nhật bởi một yêu cầu khác. Hãy tải lại và thử lại.");
        }
        return ServiceResult<SubmissionDto>.Success(response);
    }
}
