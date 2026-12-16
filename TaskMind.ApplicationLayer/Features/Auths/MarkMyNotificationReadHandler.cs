using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Handles the workflow to mark one of the signed-in user's notifications as read.</summary>
public sealed class MarkMyNotificationReadHandler :
    IRequestHandler<MarkMyNotificationReadCommand, ServiceResult>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public MarkMyNotificationReadHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Processes the request to mark one of the signed-in user's notifications as read.</summary>
    public async Task<ServiceResult> Handle(
        MarkMyNotificationReadCommand command,
        CancellationToken cancellationToken)
    {
        var accountResult = await PersonalAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult.Forbidden(accountResult.Message);

        var notification = await _dbContext.Notifications.SingleOrDefaultAsync(
            item => item.Id == command.NotificationId &&
                    item.RecipientAccountId == accountResult.Data.AccountId,
            cancellationToken);
        if (notification is null)
            return ServiceResult.NotFound("Không tìm thấy thông báo.");

        var result = notification.MarkAsRead();
        if (!result.IsSuccess)
            return ServiceResult.Failure(result.Message);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return ServiceResult.Success("Đã đánh dấu thông báo là đã đọc.");
    }
}
