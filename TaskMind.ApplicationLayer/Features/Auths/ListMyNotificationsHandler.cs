using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskMind.ApplicationLayer.Commons;
using TaskMind.ApplicationLayer.Features.Auths.Dtos;

namespace TaskMind.ApplicationLayer.Features.Auths;

/// <summary>Handles the workflow to list the signed-in user's notifications.</summary>
public sealed class ListMyNotificationsHandler :
    IRequestHandler<ListMyNotificationsQuery, ServiceResult<PersonalNotificationsDto>>
{
    private readonly IApplicationDbContext _dbContext;
    private readonly ICurrentSessionProvider _sessionProvider;

    public ListMyNotificationsHandler(IApplicationDbContext dbContext, ICurrentSessionProvider sessionProvider)
    {
        _dbContext = dbContext;
        _sessionProvider = sessionProvider;
    }

    /// <summary>Processes the request to list the signed-in user's notifications.</summary>
    public async Task<ServiceResult<PersonalNotificationsDto>> Handle(
        ListMyNotificationsQuery query,
        CancellationToken cancellationToken)
    {
        if (!PersonalQueryRules.TryGetPaging(query.Page, query.PageSize, out var skip, out var error))
            return ServiceResult<PersonalNotificationsDto>.Failure(error);

        var accountResult = await PersonalAccountResolver.ResolveAsync(
            _dbContext, _sessionProvider, cancellationToken);
        if (!accountResult.IsSuccess || accountResult.Data is null)
            return ServiceResult<PersonalNotificationsDto>.Forbidden(accountResult.Message);

        var notifications = _dbContext.Notifications.AsNoTracking()
            .Where(item => item.RecipientAccountId == accountResult.Data.AccountId);
        if (query.IsRead.HasValue)
            notifications = notifications.Where(item => item.IsRead == query.IsRead.Value);

        var totalCount = await notifications.CountAsync(cancellationToken);
        var items = await notifications
            .OrderByDescending(item => item.CreatedAtUtc)
            .ThenBy(item => item.Id)
            .Skip(skip)
            .Take(query.PageSize)
            .Select(item => new PersonalNotificationDto
            {
                Id = item.Id,
                Title = item.Title,
                Message = item.Message,
                Type = item.Type.ToString(),
                IsRead = item.IsRead,
                CreatedAtUtc = item.CreatedAtUtc
            })
            .ToListAsync(cancellationToken);

        return ServiceResult<PersonalNotificationsDto>.Success(new PersonalNotificationsDto
        {
            Items = items,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = totalCount
        });
    }
}
