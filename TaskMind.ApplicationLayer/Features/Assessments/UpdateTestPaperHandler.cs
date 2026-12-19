using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Handles updates to test-paper metadata.</summary>
public sealed class UpdateTestPaperHandler :
    IRequestHandler<UpdateTestPaperCommand, ServiceResult<TestPaperDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public UpdateTestPaperHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Checks ownership, updates the test paper, and returns its refreshed details.</summary>
    public async Task<ServiceResult<TestPaperDto>> Handle(
        UpdateTestPaperCommand command,
        CancellationToken cancellationToken)
    {
        var paper = await _dbContext.TestPapers.SingleOrDefaultAsync(
            item => item.Id == command.TestPaperId,
            cancellationToken);
        if (paper is null)
            return ServiceResult<TestPaperDto>.NotFound("Không tìm thấy bài kiểm tra.");

        var accountResult = await AssessmentAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult<TestPaperDto>.Forbidden(accountResult.Message);
        if (!await AssessmentAuthorization.CanManageOwnerAsync(
                _dbContext, accountResult.Data, paper.OwnerType, paper.OwnerId, cancellationToken))
            return ServiceResult<TestPaperDto>.Forbidden("Bạn không có quyền cập nhật bài kiểm tra này.");

        if (await _dbContext.Submissions.AnyAsync(
                submission => submission.TestPaperId == paper.Id &&
                              submission.SubmittedAtUtc != null,
                cancellationToken))
            return ServiceResult<TestPaperDto>.Failure(
                "Không thể sửa bài kiểm tra sau khi đã có bài nộp.");

        var updateResult = paper.UpdateDetails(
            command.Title, command.DurationMinutes, command.Description,
            command.Category, command.DueAtUtc);
        if (!updateResult.IsSuccess)
            return ServiceResult<TestPaperDto>.Failure(updateResult.Message);

        var response = AssessmentMappings.ToDto(paper);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<TestPaperDto>.Success(response);
    }
}
