using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

public sealed class AddTestQuestionHandler :
    IRequestHandler<AddTestQuestionCommand, ServiceResult<TestQuestionDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public AddTestQuestionHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    public async Task<ServiceResult<TestQuestionDto>> Handle(
        AddTestQuestionCommand command, CancellationToken cancellationToken)
    {
        var paper = await _dbContext.TestPapers.Include(item => item.Questions)
            .SingleOrDefaultAsync(item => item.Id == command.TestPaperId, cancellationToken);
        if (paper is null) return ServiceResult<TestQuestionDto>.NotFound("Không tìm thấy bài kiểm tra.");
        var actor = await AssessmentAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!actor.IsSuccess || actor.Data is null)
            return ServiceResult<TestQuestionDto>.Forbidden(actor.Message);
        if (!await AssessmentAuthorization.CanManageOwnerAsync(
                _dbContext, actor.Data, paper.OwnerType, paper.OwnerId, cancellationToken))
            return ServiceResult<TestQuestionDto>.Forbidden("Bạn không có quyền quản lý câu hỏi của bài kiểm tra.");
        if (await _dbContext.Submissions.AnyAsync(item => item.TestPaperId == paper.Id, cancellationToken))
            return ServiceResult<TestQuestionDto>.Failure("Không thể thay đổi ngân hàng câu hỏi sau khi tạo bài nộp.");
        var added = paper.AddQuestion(
            command.Prompt, command.Options, command.CorrectOptionIndex, command.Points);
        if (!added.IsSuccess || added.Data is null)
            return ServiceResult<TestQuestionDto>.Failure(added.Message);
        var response = AssessmentMappings.ToDto(added.Data);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<TestQuestionDto>.Success(response);
    }
}
