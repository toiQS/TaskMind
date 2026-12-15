using System.Net.Http;

namespace TaskMind.Apps.Services;

public interface IMessagingApiTransport
{
    Task<T?> SendAuthenticatedAsync<T>(
        HttpMethod method,
        string relativePath,
        object? requestBody = null,
        CancellationToken cancellationToken = default);
}

internal sealed class TaskMindMessagingApiTransport : IMessagingApiTransport
{
    public Task<T?> SendAuthenticatedAsync<T>(
        HttpMethod method,
        string relativePath,
        object? requestBody = null,
        CancellationToken cancellationToken = default) =>
        TaskMindApiClient.Shared.SendAuthenticatedAsync<T>(
            method, relativePath, requestBody, cancellationToken);
}

public sealed class MessagingApiService
{
    private const int PageSize = 100;
    private readonly IMessagingApiTransport _transport;

    public MessagingApiService() : this(new TaskMindMessagingApiTransport())
    {
    }

    public MessagingApiService(IMessagingApiTransport transport)
    {
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
    }

    public async Task<IReadOnlyList<ChatGroupDto>> ListChatGroupsAsync(
        CancellationToken cancellationToken = default)
    {
        var groups = new List<ChatGroupDto>();
        var page = 1;
        int totalCount;
        do
        {
            var result = await _transport.SendAuthenticatedAsync<ChatGroupPageDto>(
                HttpMethod.Get,
                $"chat-groups?page={page}&pageSize={PageSize}",
                cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException("API không trả về danh sách hội thoại.");
            groups.AddRange(result.Items);
            totalCount = result.TotalCount;
            if (result.Items.Count == 0)
                break;
            page++;
        } while (groups.Count < totalCount);

        return groups;
    }

    public Task<ChatGroupDto> GetChatGroupAsync(
        Guid groupId,
        CancellationToken cancellationToken = default) =>
        SendRequiredAsync<ChatGroupDto>(
            HttpMethod.Get,
            $"chat-groups/{groupId}",
            cancellationToken: cancellationToken,
            missingResponse: "API không trả về chi tiết hội thoại.");

    public async Task<IReadOnlyList<ChatMessageDto>> ListChatMessagesAsync(
        Guid groupId,
        CancellationToken cancellationToken = default)
    {
        var result = await _transport.SendAuthenticatedAsync<ChatMessagesPageDto>(
            HttpMethod.Get,
            $"chat-groups/{groupId}/messages?pageSize={PageSize}",
            cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("API không trả về tin nhắn.");
        return result.Items.OrderBy(item => item.SentAtUtc).ThenBy(item => item.Id).ToArray();
    }

    public Task<Guid> CreateChatGroupAsync(
        IEnumerable<Guid> memberAccountIds,
        CancellationToken cancellationToken = default) =>
        SendRequiredAsync<Guid>(
            HttpMethod.Post,
            "chat-groups",
            new CreateChatGroupRequest(memberAccountIds.Distinct().ToArray()),
            cancellationToken,
            "API không xác nhận việc tạo hội thoại.");

    public Task<Guid> SendMessageAsync(
        Guid groupId,
        string content,
        CancellationToken cancellationToken = default) =>
        SendRequiredAsync<Guid>(
            HttpMethod.Post,
            $"chat-groups/{groupId}/messages",
            new SendChatMessageRequest(content),
            cancellationToken,
            "API không xác nhận việc gửi tin nhắn.");

    public async Task<IReadOnlyList<NotificationDto>> ListNotificationsAsync(
        bool? isRead = null,
        CancellationToken cancellationToken = default)
    {
        var notifications = new List<NotificationDto>();
        var page = 1;
        int totalCount;
        do
        {
            var filter = isRead.HasValue ? $"&isRead={isRead.Value.ToString().ToLowerInvariant()}" : string.Empty;
            var result = await _transport.SendAuthenticatedAsync<NotificationPageDto>(
                HttpMethod.Get,
                $"me/notifications?page={page}&pageSize={PageSize}{filter}",
                cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException("API không trả về danh sách thông báo.");
            notifications.AddRange(result.Items);
            totalCount = result.TotalCount;
            if (result.Items.Count == 0)
                break;
            page++;
        } while (notifications.Count < totalCount);

        return notifications;
    }

    public Task MarkNotificationReadAsync(
        Guid notificationId,
        CancellationToken cancellationToken = default) =>
        SendAcknowledgedAsync(
            HttpMethod.Post,
            $"me/notifications/{notificationId}/read",
            cancellationToken);

    public Task MarkAllNotificationsReadAsync(CancellationToken cancellationToken = default) =>
        SendAcknowledgedAsync(HttpMethod.Post, "me/notifications/read-all", cancellationToken);

    public static string AccountLabel(Guid accountId) =>
        $"Tài khoản {accountId.ToString("N")[..8]}";

    public static string GroupLabel(Guid groupId) =>
        $"Hội thoại {groupId.ToString("N")[..8]}";

    public static string TimeLabel(DateTime sentAtUtc) =>
        sentAtUtc.ToLocalTime().ToString("HH:mm");

    private async Task<T> SendRequiredAsync<T>(
        HttpMethod method,
        string path,
        object? requestBody = null,
        CancellationToken cancellationToken = default,
        string missingResponse = "API không trả về dữ liệu.")
    {
        var result = await _transport.SendAuthenticatedAsync<T>(
            method, path, requestBody, cancellationToken);
        if (result is null || result.Equals(default(T)))
            throw new InvalidOperationException(missingResponse);
        return result;
    }

    private async Task SendAcknowledgedAsync(
        HttpMethod method,
        string path,
        CancellationToken cancellationToken)
    {
        await _transport.SendAuthenticatedAsync<object>(
            method, path, cancellationToken: cancellationToken);
    }

    public sealed record ChatGroupDto(
        Guid Id,
        IReadOnlyCollection<Guid> MemberAccountIds,
        DateTime CreatedAtUtc);

    public sealed record ChatGroupPageDto(
        IReadOnlyCollection<ChatGroupDto> Items,
        int Page,
        int PageSize,
        int TotalCount);

    public sealed record ChatMessageDto(
        Guid Id,
        Guid SenderAccountId,
        string? Content,
        string Status,
        DateTime SentAtUtc);

    public sealed record ChatMessagesPageDto(
        IReadOnlyCollection<ChatMessageDto> Items,
        int PageSize);

    public sealed record CreateChatGroupRequest(IReadOnlyCollection<Guid> MemberAccountIds);
    public sealed record SendChatMessageRequest(string Content);

    public sealed record NotificationDto(
        Guid Id,
        string Title,
        string Message,
        string Type,
        bool IsRead,
        DateTime CreatedAtUtc);

    public sealed record NotificationPageDto(
        IReadOnlyCollection<NotificationDto> Items,
        int Page,
        int PageSize,
        int TotalCount);
}
