using MediatR;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Handles the workflow to create a review for a target.</summary>
public sealed class CreateReviewHandler : IRequestHandler<CreateReviewCommand, ServiceResult<Guid>>
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentSessionProvider _session;
    public CreateReviewHandler(IApplicationDbContext db, ICurrentSessionProvider session)
    {
        _db = db;
        _session = session;
    }

    /// <summary>Processes the request to create a review for a target.</summary>
    public async Task<ServiceResult<Guid>> Handle(CreateReviewCommand command, CancellationToken ct)
    {
        if (!Enum.TryParse<ReviewTargetType>(command.Request.TargetType, true, out var targetType) ||
            !Enum.IsDefined(targetType) ||
            !string.Equals(
                Enum.GetName(targetType),
                command.Request.TargetType?.Trim(),
                StringComparison.OrdinalIgnoreCase))
            return ServiceResult<Guid>.Failure("Loại đối tượng đánh giá không hợp lệ.");
        var account = await RecruitmentRules.GetCurrentAccount(_db, _session, ct);
        if (account is null || !account.IsVerified || account.Status != EntityStatus.Active)
            return ServiceResult<Guid>.Forbidden();
        if (!await RecruitmentRules.CanReview(_db, account, targetType, command.Request.TargetId, ct))
            return ServiceResult<Guid>.Forbidden("Bạn chưa có quan hệ đã xác minh để đánh giá đối tượng này.");
        var created = Review.Create(targetType, command.Request.TargetId, account.Id,
            command.Request.Rating, command.Request.Comment);
        if (!created.IsSuccess || created.Data is null)
            return ServiceResult<Guid>.Failure(created.Message);
        _db.Reviews.Add(created.Data);
        await _db.SaveChangesAsync(ct);
        return ServiceResult<Guid>.Success(created.Data.Id, "Đã gửi đánh giá.");
    }
}
