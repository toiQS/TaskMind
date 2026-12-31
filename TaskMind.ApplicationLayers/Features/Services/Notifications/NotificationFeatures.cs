using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayers.Commons;
using TaskMind.ApplicationLayers.Models.Results;
using TaskMind.DomainLayers.Commons;

namespace TaskMind.ApplicationLayers.Features.Services.Notifications;

public sealed record ListMyNotificationsQuery(int Page, int PageSize)
    : IRequest<ServiceResult<PageResult<NotificationResult>>>;
public sealed record MarkMyNotificationReadCommand(Guid NotificationId) : IRequest<ServiceResult>;
public sealed record MarkAllMyNotificationsReadCommand : IRequest<ServiceResult>;

public sealed class NotificationHandlers(IApplicationDbContext db, ICurrentSessionProvider session) :
    IRequestHandler<ListMyNotificationsQuery, ServiceResult<PageResult<NotificationResult>>>,
    IRequestHandler<MarkMyNotificationReadCommand, ServiceResult>,
    IRequestHandler<MarkAllMyNotificationsReadCommand, ServiceResult>
{
    public async Task<ServiceResult<PageResult<NotificationResult>>> Handle(ListMyNotificationsQuery query,
        CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId)
            return ServiceResult<PageResult<NotificationResult>>.Unauthorized();

        var (page, size) = Paging.Normalize(query.Page, query.PageSize);
        var source = db.Notifications.AsNoTracking().Where(n => n.RecipientAccountId == userId);
        var total = await source.CountAsync(ct);
        var items = await source.OrderByDescending(n => n.CreateAt)
            .Skip((page - 1) * size).Take(size).ToListAsync(ct);

        return ServiceResult<PageResult<NotificationResult>>.Success(new(
            items.Select(n => new NotificationResult(n.Id, n.Title, n.Message,
                new DateTimeOffset(DateTime.SpecifyKind(n.CreateAt, DateTimeKind.Utc)), n.IsRead, n.Link))
                .ToArray(), page, size, total));
    }

    public async Task<ServiceResult> Handle(MarkMyNotificationReadCommand command, CancellationToken ct)
    {
        var userId = session.GetUserId();
        var item = await db.Notifications.SingleOrDefaultAsync(
            n => n.Id == command.NotificationId && n.RecipientAccountId == userId, ct);
        if (item is null) return ServiceResult.NotFound("Không tìm thấy thông báo.");

        item.MarkRead();
        await db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã đánh dấu đã đọc.");
    }

    public async Task<ServiceResult> Handle(MarkAllMyNotificationsReadCommand command, CancellationToken ct)
    {
        if (session.GetUserId() is not { } userId) return ServiceResult.Unauthorized();
        var unread = await db.Notifications
            .Where(n => n.RecipientAccountId == userId && !n.IsRead).ToListAsync(ct);

        foreach (var item in unread) item.MarkRead();
        await db.SaveChangesAsync(ct);
        return ServiceResult.Success("Đã đánh dấu tất cả đã đọc.");
    }
}
