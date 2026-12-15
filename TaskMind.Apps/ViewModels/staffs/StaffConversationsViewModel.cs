using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Net.Http;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffConversationsViewModel : ViewModelBase
{
    private readonly MessagingApiService _messaging = new();
    private readonly HashSet<Guid> _sentMessageIds = [];
    private readonly ConversationMessageViewCollection _selectedMessages;
    private Conversation? _selectedConversation;
    private string _messageText = string.Empty;
    private bool _isMembersPanelOpen;
    private string _statusMessage = "Đang tải hội thoại từ máy chủ…";
    private bool _isLoadingConversations;
    private Task? _initializationTask;

    public StaffConversationsViewModel()
    {
        Conversations = [];
        _selectedMessages = new ConversationMessageViewCollection(Guid.Empty);
        SendMessageCommand = new AsyncRelayCommand(SendMessageAsync, () => HasMessageText && SelectedConversation is not null);
        ToggleMembersPanelCommand = new RelayCommand(_ => IsMembersPanelOpen = !IsMembersPanelOpen);
    }

    public ObservableCollection<Conversation> Conversations { get; }
    public ObservableCollection<ConversationMessageView> SelectedMessages => _selectedMessages;
    public Conversation? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            var previous = _selectedConversation;
            if (!SetProperty(ref _selectedConversation, value))
                return;

            if (previous is not null)
                previous.Messages.CollectionChanged -= OnSelectedMessagesChanged;
            if (value is not null)
                value.Messages.CollectionChanged += OnSelectedMessagesChanged;
            _selectedMessages.SetSource(value);
            OnPropertyChanged(nameof(HasMessages));
            OnPropertyChanged(nameof(HasNoMessages));
            OnPropertyChanged(nameof(SelectedMemberCount));
        }
    }

    public string MessageText
    {
        get => _messageText;
        set
        {
            if (SetProperty(ref _messageText, value))
                OnPropertyChanged(nameof(HasMessageText));
        }
    }

    public bool IsMembersPanelOpen
    {
        get => _isMembersPanelOpen;
        private set => SetProperty(ref _isMembersPanelOpen, value);
    }

    public bool HasMessages => SelectedConversation?.Messages.Count > 0;
    public bool HasNoMessages => !HasMessages;
    public bool HasMessageText => !string.IsNullOrWhiteSpace(MessageText);
    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(DataNotice));
        }
    }
    public int SelectedMemberCount => SelectedConversation?.Members.Count ?? 0;
    public AsyncRelayCommand SendMessageCommand { get; }
    public RelayCommand ToggleMembersPanelCommand { get; }
    public string DataNotice => string.IsNullOrWhiteSpace(StatusMessage)
        ? "HỘI THOẠI ĐƯỢC ĐỒNG BỘ TỪ MÁY CHỦ"
        : StatusMessage;

    public Task InitializeAsync() =>
        _initializationTask ??= LoadConversationsAsync();

    public Task LoadSelectedConversationAsync() =>
        !_isLoadingConversations && SelectedConversation is { } selected
            ? LoadMessagesAsync(selected)
            : Task.CompletedTask;

    private async Task LoadConversationsAsync()
    {
        _isLoadingConversations = true;
        try
        {
            var groups = await _messaging.ListChatGroupsAsync();
            Conversations.Clear();
            foreach (var group in groups)
            {
                var conversation = new Conversation(
                    group.Id,
                    MessagingApiService.GroupLabel(group.Id),
                    $"{group.MemberAccountIds.Count} thành viên · {group.CreatedAtUtc.ToLocalTime():dd/MM/yyyy}",
                    Array.Empty<ConversationMessage>(),
                    group.MemberAccountIds.Select(id =>
                        new ConversationMember(id, MessagingApiService.AccountLabel(id), "Tài khoản")));
                Conversations.Add(conversation);
            }
            StatusMessage = groups.Count == 0 ? "Máy chủ chưa có hội thoại." : string.Empty;
            SelectedConversation = Conversations.FirstOrDefault();
            if (SelectedConversation is { } selected)
                await LoadMessagesAsync(selected);
        }
        catch (Exception exception) when (IsExpectedMessagingException(exception))
        {
            StatusMessage = $"Không tải được hội thoại: {exception.Message}";
        }
        finally
        {
            _isLoadingConversations = false;
        }
    }

    private async Task LoadMessagesAsync(Conversation conversation)
    {
        try
        {
            var group = await _messaging.GetChatGroupAsync(conversation.Id);
            conversation.Members.Clear();
            foreach (var id in group.MemberAccountIds)
                conversation.Members.Add(new ConversationMember(id, MessagingApiService.AccountLabel(id), "Tài khoản"));
            var messages = await _messaging.ListChatMessagesAsync(conversation.Id);
            conversation.Messages.Clear();
            foreach (var message in messages)
            {
                conversation.AddMessage(new ConversationMessage(
                    _sentMessageIds.Contains(message.Id) ? Guid.Empty : message.SenderAccountId,
                    MessagingApiService.AccountLabel(message.SenderAccountId),
                    message.Content ?? "[Tin nhắn đã được thu hồi]",
                    MessagingApiService.TimeLabel(message.SentAtUtc)));
            }
            StatusMessage = string.Empty;
        }
        catch (Exception exception) when (IsExpectedMessagingException(exception))
        {
            StatusMessage = $"Không tải được tin nhắn: {exception.Message}";
        }
    }

    private void OnSelectedMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasMessages));
        OnPropertyChanged(nameof(HasNoMessages));
    }

    private async Task SendMessageAsync()
    {
        if (SelectedConversation is not { } conversation || string.IsNullOrWhiteSpace(MessageText))
            return;

        var content = MessageText.Trim();
        try
        {
            var messageId = await _messaging.SendMessageAsync(conversation.Id, content);
            _sentMessageIds.Add(messageId);
            MessageText = string.Empty;
            await LoadMessagesAsync(conversation);
            if (string.IsNullOrWhiteSpace(StatusMessage))
                StatusMessage = "Tin nhắn đã được gửi.";
        }
        catch (Exception exception) when (IsExpectedMessagingException(exception))
        {
            StatusMessage = $"Không gửi được tin nhắn: {exception.Message}";
        }
    }

    private static bool IsExpectedMessagingException(Exception exception) =>
        exception is TaskMindApiException or HttpRequestException or TaskCanceledException or
            TimeoutException or InvalidOperationException;
}

