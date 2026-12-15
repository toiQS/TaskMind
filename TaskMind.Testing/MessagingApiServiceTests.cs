using System.Net.Http;
using TaskMind.Apps.Services;

namespace TaskMind.Testing;

[TestClass]
public sealed class MessagingApiServiceTests
{
    [TestMethod]
    public async Task ListChatGroupsAsync_FollowsPageCount()
    {
        var firstGroup = new MessagingApiService.ChatGroupDto(
            Guid.NewGuid(), [Guid.NewGuid()], DateTime.UtcNow);
        var secondGroup = new MessagingApiService.ChatGroupDto(
            Guid.NewGuid(), [Guid.NewGuid()], DateTime.UtcNow);
        var transport = new FakeTransport(
            new MessagingApiService.ChatGroupPageDto([firstGroup], 1, 100, 2),
            new MessagingApiService.ChatGroupPageDto([secondGroup], 2, 100, 2));
        var service = new MessagingApiService(transport);

        var groups = await service.ListChatGroupsAsync();

        CollectionAssert.AreEqual(new[] { firstGroup, secondGroup }, groups.ToArray());
        CollectionAssert.AreEqual(
            new[] { "chat-groups?page=1&pageSize=100", "chat-groups?page=2&pageSize=100" },
            transport.Calls.Select(call => call.Path).ToArray());
    }

    [TestMethod]
    public async Task SendMessageAsync_UsesProtectedSendContract()
    {
        var groupId = Guid.NewGuid();
        var messageId = Guid.NewGuid();
        var transport = new FakeTransport(messageId);
        var service = new MessagingApiService(transport);

        var result = await service.SendMessageAsync(groupId, "Hello");

        Assert.AreEqual(messageId, result);
        var call = transport.Calls.Single();
        Assert.AreEqual(HttpMethod.Post, call.Method);
        Assert.AreEqual($"chat-groups/{groupId}/messages", call.Path);
        Assert.IsInstanceOfType<MessagingApiService.SendChatMessageRequest>(call.Body);
        Assert.AreEqual("Hello", ((MessagingApiService.SendChatMessageRequest)call.Body!).Content);
    }

    [TestMethod]
    public async Task Notifications_ListFilterAndMarkRead_UseSupportedEndpoints()
    {
        var notification = new MessagingApiService.NotificationDto(
            Guid.NewGuid(), "New message", "A message arrived", "System", false, DateTime.UtcNow);
        var transport = new FakeTransport(
            new MessagingApiService.NotificationPageDto([notification], 1, 100, 1),
            null);
        var service = new MessagingApiService(transport);

        var result = await service.ListNotificationsAsync(isRead: false);
        await service.MarkNotificationReadAsync(notification.Id);

        CollectionAssert.AreEqual(new[] { notification }, result.ToArray());
        Assert.AreEqual("me/notifications?page=1&pageSize=100&isRead=false", transport.Calls[0].Path);
        Assert.AreEqual(HttpMethod.Post, transport.Calls[1].Method);
        Assert.AreEqual($"me/notifications/{notification.Id}/read", transport.Calls[1].Path);
    }

    private sealed class FakeTransport(params object?[] responses) : IMessagingApiTransport
    {
        private readonly Queue<object?> _responses = new(responses);
        public List<ApiCall> Calls { get; } = [];

        public Task<T?> SendAuthenticatedAsync<T>(
            HttpMethod method,
            string relativePath,
            object? requestBody = null,
            CancellationToken cancellationToken = default)
        {
            Calls.Add(new ApiCall(method, relativePath, requestBody));
            var response = _responses.Dequeue();
            return Task.FromResult(response is null ? default : (T)response);
        }
    }

    private sealed record ApiCall(HttpMethod Method, string Path, object? Body);
}
