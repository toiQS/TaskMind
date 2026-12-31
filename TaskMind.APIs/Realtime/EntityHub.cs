using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TaskMind.ApplicationLayers.Commons;

namespace TaskMind.APIs.Realtime;

[Authorize]
public sealed class EntityHub(RealtimeAccess access) : Hub
{
    public static string Group(string type, Guid id) => $"{type}:{id:N}";

    public async Task Watch(string type, Guid id)
    {
        if (!Guid.TryParse(Context.User?.FindFirst("sub")?.Value, out var userId) ||
            !await access.CanWatchAsync(userId, type, id, Context.ConnectionAborted))
            throw new HubException("Bạn không có quyền theo dõi dữ liệu này.");

        await Groups.AddToGroupAsync(Context.ConnectionId, Group(type, id));
    }

    public Task Unwatch(string type, Guid id) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, Group(type, id));
}

/// <summary>Gửi thông báo sau khi request xử lý xong, lúc transaction đã commit.</summary>
public sealed class ChangeNotificationMiddleware(RequestDelegate next,
    ILogger<ChangeNotificationMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, IApplicationDbContext db,
        IHubContext<EntityHub> hub)
    {
        await next(context);
        if (context.Response.StatusCode >= 400) return;

        foreach (var change in db.DrainChanges())
        {
            try
            {
                await hub.Clients.Group(EntityHub.Group(change.Type, change.Id))
                    .SendAsync("changed", change);
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Không gửi được thông báo realtime.");
            }
        }
    }
}