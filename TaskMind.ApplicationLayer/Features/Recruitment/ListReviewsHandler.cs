using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Recruitment;

/// <summary>Handles the workflow to list reviews for a target.</summary>
public sealed class ListReviewsHandler : IRequestHandler<ListReviewsQuery, ServiceResult<ReviewPageDto>>
{
    private readonly IApplicationDbContext _db;
    public ListReviewsHandler(IApplicationDbContext db) => _db = db;

    /// <summary>Processes the request to list reviews for a target.</summary>
    public async Task<ServiceResult<ReviewPageDto>> Handle(ListReviewsQuery query, CancellationToken ct)
    {
        if (!RecruitmentRules.TryPaging(query.Page, query.PageSize, out var skip))
            return ServiceResult<ReviewPageDto>.Failure("Page hoặc PageSize không hợp lệ.");
        if (!Enum.IsDefined(query.TargetType) || query.TargetId == Guid.Empty)
            return ServiceResult<ReviewPageDto>.Failure("Đối tượng đánh giá không hợp lệ.");
        var reviews = _db.Reviews.AsNoTracking().Where(review =>
            review.TargetType == query.TargetType &&
            review.TargetRefId == query.TargetId &&
            review.Status == EntityStatus.Active);
        var total = await reviews.CountAsync(ct);
        var average = total == 0 ? (double?)null : await reviews.AverageAsync(item => (double)item.Rating, ct);
        var items = await (
                from review in reviews
                join account in _db.Accounts.AsNoTracking() on review.ReviewerAccountId equals account.Id
                orderby review.CreatedAtUtc descending, review.Id
                select new ReviewItemDto(
                    review.Id,
                    review.TargetType.ToString(),
                    review.TargetRefId,
                    review.ReviewerAccountId,
                    account.Profile.NickName,
                    review.Rating,
                    review.Comment,
                    review.CreatedAtUtc))
            .Skip(skip).Take(query.PageSize).ToListAsync(ct);
        return ServiceResult<ReviewPageDto>.Success(
            new ReviewPageDto(items, query.Page, query.PageSize, total, average));
    }
}
