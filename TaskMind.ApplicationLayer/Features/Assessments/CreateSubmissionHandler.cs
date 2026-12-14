using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Handles creation of a learner's submission attempt.</summary>
public sealed class CreateSubmissionHandler :
    IRequestHandler<CreateSubmissionCommand, ServiceResult<SubmissionDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public CreateSubmissionHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Creates a submission for the active account's linked user and returns its details.</summary>
    public async Task<ServiceResult<SubmissionDto>> Handle(
        CreateSubmissionCommand command,
        CancellationToken cancellationToken)
    {
        var accountResult = await AssessmentAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult<SubmissionDto>.Forbidden(accountResult.Message);

        var paper = await _dbContext.TestPapers.AsNoTracking().SingleOrDefaultAsync(
            item => item.Id == command.TestPaperId && item.Status == EntityStatus.Active,
            cancellationToken);
        if (paper is null)
            return ServiceResult<SubmissionDto>.NotFound("Không tìm thấy bài kiểm tra đang hoạt động.");
        if (!await AssessmentAuthorization.IsOwnerActiveAsync(
                _dbContext, paper.OwnerType, paper.OwnerId, cancellationToken))
            return ServiceResult<SubmissionDto>.Failure("Đơn vị sở hữu bài kiểm tra không còn hoạt động.");

        if (!accountResult.Data.UserId.HasValue)
            return ServiceResult<SubmissionDto>.Forbidden("Tài khoản này không được liên kết với một hồ sơ User.");

        var createResult = Submission.Create(paper.Id, accountResult.Data.UserId.Value);
        if (!createResult.IsSuccess || createResult.Data is null)
            return ServiceResult<SubmissionDto>.Failure(createResult.Message);

        var response = AssessmentMappings.ToDto(createResult.Data, paper.Title);
        _dbContext.Submissions.Add(createResult.Data);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<SubmissionDto>.Success(response);
    }
}
