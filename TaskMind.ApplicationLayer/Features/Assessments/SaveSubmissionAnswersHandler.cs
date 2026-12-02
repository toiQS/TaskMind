using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

public sealed class SaveSubmissionAnswersHandler :
    IRequestHandler<SaveSubmissionAnswersCommand, ServiceResult>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public SaveSubmissionAnswersHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    public async Task<ServiceResult> Handle(SaveSubmissionAnswersCommand command, CancellationToken cancellationToken)
    {
        var actor = await AssessmentAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!actor.IsSuccess || actor.Data?.UserId is null)
            return ServiceResult.Forbidden(actor.Message);
        var submission = await _dbContext.Submissions.Include(item => item.Answers)
            .SingleOrDefaultAsync(item => item.Id == command.SubmissionId &&
                                          item.UserId == actor.Data.UserId.Value, cancellationToken);
        if (submission is null) return ServiceResult.NotFound("Không tìm thấy bài nộp của bạn.");
        var paper = await _dbContext.TestPapers.Include(item => item.Questions)
            .SingleOrDefaultAsync(item => item.Id == submission.TestPaperId, cancellationToken);
        if (paper is null) return ServiceResult.NotFound("Không tìm thấy bài kiểm tra.");
        var saved = submission.SaveAnswers(paper, command.Answers);
        if (!saved.IsSuccess) return ServiceResult.Failure(saved.Message);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success("Đã lưu câu trả lời.");
    }
}
