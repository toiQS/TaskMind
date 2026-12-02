using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;
using TaskMind.DomainLayer.TaskMind.Domain.Commons.Result;
using TaskMind.DomainLayer.TaskMind.Domain.Entities;
using TaskMind.DomainLayer.TaskMind.Domain.Enums;

namespace TaskMind.ApplicationLayer.Features.Auths;

public sealed class MarkAllMyNotificationsReadHandler :
    IRequestHandler<MarkAllMyNotificationsReadCommand, ServiceResult>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public MarkAllMyNotificationsReadHandler(
        IApplicationDbContext dbContext,
        ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    public async Task<ServiceResult> Handle(
        MarkAllMyNotificationsReadCommand command,
        CancellationToken cancellationToken)
    {
        var accountResult = await PersonalAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult.Forbidden(accountResult.Message);

        var unreadNotifications = await _dbContext.Notifications
            .Where(item => item.RecipientAccountId == accountResult.Data.AccountId && !item.IsRead)
            .ToListAsync(cancellationToken);
        foreach (var notification in unreadNotifications)
            notification.MarkAsRead();

        if (unreadNotifications.Count > 0)
            await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success($"Đã đánh dấu {unreadNotifications.Count} thông báo là đã đọc.");
    }
}
