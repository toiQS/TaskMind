using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Handles grading of assessment submissions.</summary>
public sealed class GradeSubmissionHandler :
    IRequestHandler<GradeSubmissionCommand, ServiceResult<SubmissionDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public GradeSubmissionHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Checks grading authority, records the score, and returns the graded submission.</summary>
    public async Task<ServiceResult<SubmissionDto>> Handle(
        GradeSubmissionCommand command,
        CancellationToken cancellationToken)
    {
        if (command.Score < 0)
            return ServiceResult<SubmissionDto>.Failure("Điểm số không thể nhỏ hơn 0.");

        var accountResult = await AssessmentAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult<SubmissionDto>.Forbidden(accountResult.Message);

        var submission = await _dbContext.Submissions.SingleOrDefaultAsync(
            item => item.Id == command.SubmissionId,
            cancellationToken);
        if (submission is null)
            return ServiceResult<SubmissionDto>.NotFound("Không tìm thấy bài nộp.");

        var paper = await _dbContext.TestPapers.SingleOrDefaultAsync(
            item => item.Id == submission.TestPaperId,
            cancellationToken);
        if (paper is null)
            return ServiceResult<SubmissionDto>.Failure("Bài nộp không còn bài kiểm tra hợp lệ.");

        if (!await AssessmentAuthorization.CanManageOwnerAsync(
                _dbContext, accountResult.Data, paper.OwnerType, paper.OwnerId, cancellationToken))
            return ServiceResult<SubmissionDto>.Forbidden("Bạn không có quyền chấm bài này.");

        var gradeResult = submission.Grade(command.Score);
        if (!gradeResult.IsSuccess)
            return ServiceResult<SubmissionDto>.Failure(gradeResult.Message);

        var response = AssessmentMappings.ToDto(submission, paper.Title);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<SubmissionDto>.Failure(
                "Bài nộp vừa được cập nhật bởi một yêu cầu khác. Hãy tải lại và thử lại.");
        }

        return ServiceResult<SubmissionDto>.Success(response, "Chấm điểm thành công.");
    }
}
