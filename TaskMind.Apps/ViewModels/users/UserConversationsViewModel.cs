using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Net.Http;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserConversationsViewModel : ViewModelBase
{
    private readonly MessagingApiService _messaging = new();
    private readonly Dictionary<UserConversation, Guid> _conversationIds = [];
    private readonly HashSet<Guid> _sentMessageIds = [];
    private UserConversation? _selectedConversation;
    private string _messageText = string.Empty;
    private string _selectedTab = "Messages";
    private string _statusMessage = "Đang tải hội thoại từ máy chủ…";
    private Task? _initializationTask;

    public UserConversationsViewModel()
    {
        Conversations = [];
        SendMessageCommand = new AsyncRelayCommand(SendMessageAsync,
            () => SelectedConversation is not null &&
                  _conversationIds.ContainsKey(SelectedConversation) &&
                  !string.IsNullOrWhiteSpace(MessageText));
        SelectConversationCommand = new AsyncRelayCommand(SelectConversationAsync,
            conversation => conversation is UserConversation selected &&
                           Conversations.Contains(selected) &&
                           _conversationIds.ContainsKey(selected));
        SelectTabCommand = new RelayCommand(tab =>
        {
            if (tab is string value)
            {
                _selectedTab = value;
                OnPropertyChanged(nameof(IsMessagesSelected));
                OnPropertyChanged(nameof(IsMembersSelected));
            }
        });
        SetStatusCard("Đang tải hội thoại từ máy chủ…");
    }

    public ObservableCollection<UserConversation> Conversations { get; }
    public AsyncRelayCommand SendMessageCommand { get; }
    public RelayCommand SelectTabCommand { get; }
    public AsyncRelayCommand SelectConversationCommand { get; }
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }
    public bool IsMessagesSelected => _selectedTab == "Messages";
    public bool IsMembersSelected => _selectedTab == "Members";
    public UserConversation? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            if (SetProperty(ref _selectedConversation, value))
            {
                OnPropertyChanged(nameof(HasSelectedConversation));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }
    public bool HasSelectedConversation => SelectedConversation is not null;
    public string MessageText
    {
        get => _messageText;
        set
        {
            if (SetProperty(ref _messageText, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    public Task InitializeAsync() =>
        _initializationTask ??= LoadConversationsAsync();

    private async Task SelectConversationAsync(object? parameter)
    {
        if (parameter is not UserConversation selected ||
            !_conversationIds.TryGetValue(selected, out var groupId))
            return;

        SelectedConversation = selected;
        await LoadMessagesAsync(selected, groupId);
    }

    private async Task LoadConversationsAsync()
    {
        try
        {
            var groups = await _messaging.ListChatGroupsAsync();
            Conversations.Clear();
            _conversationIds.Clear();
            foreach (var group in groups)
            {
                var conversation = new UserConversation(
                    MessagingApiService.GroupLabel(group.Id),
                    $"{group.MemberAccountIds.Count} thành viên · {group.CreatedAtUtc.ToLocalTime():dd/MM/yyyy}",
                    group.MemberAccountIds.Select(id =>
                        new UserConversationMember(MessagingApiService.AccountLabel(id), "Tài khoản")),
                    Array.Empty<UserConversationMessage>());
                Conversations.Add(conversation);
                _conversationIds.Add(conversation, group.Id);
            }

            if (groups.Count == 0)
            {
                StatusMessage = "Máy chủ chưa có hội thoại.";
                SetStatusCard(StatusMessage);
                return;
            }

            StatusMessage = string.Empty;
            SelectedConversation = Conversations.FirstOrDefault();
            if (SelectedConversation is not null &&
                _conversationIds.TryGetValue(SelectedConversation, out var selectedId))
                await LoadMessagesAsync(SelectedConversation, selectedId);
        }
        catch (Exception exception) when (IsExpectedMessagingException(exception))
        {
            StatusMessage = $"Không tải được hội thoại: {exception.Message}";
            SetStatusCard(StatusMessage);
        }
    }

    private async Task LoadMessagesAsync(UserConversation conversation, Guid groupId)
    {
        try
        {
            var group = await _messaging.GetChatGroupAsync(groupId);
            conversation.Members.Clear();
            foreach (var id in group.MemberAccountIds)
                conversation.Members.Add(new UserConversationMember(
                    MessagingApiService.AccountLabel(id), "Tài khoản"));
            var messages = await _messaging.ListChatMessagesAsync(groupId);
            conversation.Messages.Clear();
            foreach (var message in messages)
            {
                conversation.Messages.Add(new UserConversationMessage(
                    _sentMessageIds.Contains(message.Id)
                        ? "Bạn"
                        : MessagingApiService.AccountLabel(message.SenderAccountId),
                    message.Content ?? "[Tin nhắn đã được thu hồi]",
                    message.SentAtUtc.ToLocalTime()));
            }
            StatusMessage = string.Empty;
        }
        catch (Exception exception) when (IsExpectedMessagingException(exception))
        {
            StatusMessage = $"Không tải được tin nhắn: {exception.Message}";
            conversation.Messages.Clear();
            conversation.Messages.Add(new UserConversationMessage(
                "Trạng thái", StatusMessage, DateTime.Now));
        }
    }

    private async Task SendMessageAsync()
    {
        if (SelectedConversation is not { } conversation ||
            !_conversationIds.TryGetValue(conversation, out var groupId) ||
            string.IsNullOrWhiteSpace(MessageText))
            return;

        try
        {
            var messageId = await _messaging.SendMessageAsync(groupId, MessageText.Trim());
            _sentMessageIds.Add(messageId);
            MessageText = string.Empty;
            await LoadMessagesAsync(conversation, groupId);
        }
        catch (Exception exception) when (IsExpectedMessagingException(exception))
        {
            StatusMessage = $"Không gửi được tin nhắn: {exception.Message}";
            conversation.Messages.Add(new UserConversationMessage(
                "Trạng thái", StatusMessage, DateTime.Now));
        }
    }

    private void SetStatusCard(string message)
    {
        Conversations.Clear();
        _conversationIds.Clear();
        var status = new UserConversation(
            "Trạng thái hội thoại",
            message,
            Array.Empty<UserConversationMember>(),
            Array.Empty<UserConversationMessage>());
        Conversations.Add(status);
        SelectedConversation = status;
    }

    private static bool IsExpectedMessagingException(Exception exception) =>
        exception is TaskMindApiException or HttpRequestException or TaskCanceledException or
            TimeoutException or InvalidOperationException;
}
