using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Assessments.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Assessments;

/// <summary>Handles creation of assessment test papers.</summary>
public sealed class CreateTestPaperHandler :
    IRequestHandler<CreateTestPaperCommand, ServiceResult<TestPaperDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public CreateTestPaperHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Validates the owner's access and creates the requested test paper.</summary>
    public async Task<ServiceResult<TestPaperDto>> Handle(
        CreateTestPaperCommand command,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(command.OwnerType) ||
            (command.OwnerType != TestOwnerType.Platform && command.OwnerId == Guid.Empty))
            return ServiceResult<TestPaperDto>.Failure("Chủ sở hữu bài kiểm tra không hợp lệ.");
        if (string.IsNullOrWhiteSpace(command.Title) || command.DurationMinutes <= 0)
            return ServiceResult<TestPaperDto>.Failure("Tiêu đề phải có nội dung và thời lượng phải lớn hơn 0.");

        var accountResult = await AssessmentAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult<TestPaperDto>.Forbidden(accountResult.Message);
        var ownerId = command.OwnerId;
        if (command.OwnerType == TestOwnerType.Platform)
        {
            if (accountResult.Data.Account is not Admin)
                return ServiceResult<TestPaperDto>.Forbidden(
                    "Chỉ quản trị viên hệ thống được tạo bài đánh giá toàn nền tảng.");
            ownerId = accountResult.Data.Account.Id;
        }
        if (!await AssessmentAuthorization.CanManageOwnerAsync(
                _dbContext, accountResult.Data, command.OwnerType, ownerId, cancellationToken))
            return ServiceResult<TestPaperDto>.Forbidden("Bạn không có quyền quản lý bài kiểm tra của đơn vị này.");

        var createResult = TestPaper.Create(
            command.OwnerType, ownerId, command.Title, command.DurationMinutes,
            command.Description, command.Category, command.DueAtUtc);
        if (!createResult.IsSuccess || createResult.Data is null)
            return ServiceResult<TestPaperDto>.Failure(createResult.Message);

        var response = AssessmentMappings.ToDto(createResult.Data);
        _dbContext.TestPapers.Add(createResult.Data);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult<TestPaperDto>.Success(response);
    }
}
