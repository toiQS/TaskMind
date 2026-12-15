using System.Collections.ObjectModel;
using System.Net.Http;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Teachers;

public sealed class TeacherConversationsViewModel : ViewModelBase
{
    private readonly MessagingApiService _messaging = new();
    private readonly HashSet<Guid> _sentMessageIds = [];
    private readonly Dictionary<TeacherConversation, Conversation> _conversationSources = [];
    private TeacherConversation? _selectedConversation;
    private string _messageText = string.Empty;
    private bool _isMembersDialogOpen;
    private bool _isLoading;
    private string _statusMessage = "Đang tải hội thoại từ máy chủ…";
    private bool _isLoadingConversations;
    private Task? _initializationTask;

    public TeacherConversationsViewModel()
    {
        Conversations = [];
        SendMessageCommand = new AsyncRelayCommand(SendMessageAsync, () => HasMessageText && SelectedConversation is not null);
        OpenMembersCommand = new RelayCommand(_ => IsMembersDialogOpen = true);
        CloseMembersCommand = new RelayCommand(_ => IsMembersDialogOpen = false);
    }

    public ObservableCollection<TeacherConversation> Conversations { get; }
    public TeacherConversation? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            if (SetProperty(ref _selectedConversation, value))
                OnPropertyChanged(nameof(HasSelectedConversation));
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

    public bool HasMessageText => !string.IsNullOrWhiteSpace(MessageText);
    public bool HasSelectedConversation => SelectedConversation is not null;
    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(DataNotice));
        }
    }
    public AsyncRelayCommand SendMessageCommand { get; }
    public RelayCommand OpenMembersCommand { get; }
    public RelayCommand CloseMembersCommand { get; }
    public bool IsMembersDialogOpen
    {
        get => _isMembersDialogOpen;
        private set => SetProperty(ref _isMembersDialogOpen, value);
    }
    public string DataNotice => _isLoading
        ? "ĐANG TẢI HỘI THOẠI TỪ MÁY CHỦ"
        : string.IsNullOrWhiteSpace(StatusMessage)
            ? "HỘI THOẠI ĐƯỢC ĐỒNG BỘ TỪ MÁY CHỦ"
            : StatusMessage;

    public Task InitializeAsync() =>
        _initializationTask ??= LoadConversationsAsync();

    public Task LoadSelectedConversationAsync() =>
        !_isLoadingConversations &&
        SelectedConversation is { } selected &&
        _conversationSources.TryGetValue(selected, out var source)
            ? LoadMessagesAsync(selected, source)
            : Task.CompletedTask;

    private async Task LoadConversationsAsync()
    {
        _isLoading = true;
        _isLoadingConversations = true;
        OnPropertyChanged(nameof(DataNotice));
        try
        {
            var groups = await _messaging.ListChatGroupsAsync();
            Conversations.Clear();
            _conversationSources.Clear();
            foreach (var group in groups)
            {
                var source = new Conversation(
                    group.Id,
                    MessagingApiService.GroupLabel(group.Id),
                    $"{group.MemberAccountIds.Count} thành viên · {group.CreatedAtUtc.ToLocalTime():dd/MM/yyyy}",
                    Array.Empty<ConversationMessage>(),
                    group.MemberAccountIds.Select(id =>
                        new ConversationMember(id, MessagingApiService.AccountLabel(id), "Tài khoản")));
                var view = new TeacherConversation(
                    source, TeacherDashboardViewModel.PreviewTeacherId,
                    MessagingApiService.AccountLabel(TeacherDashboardViewModel.PreviewTeacherId));
                _conversationSources.Add(view, source);
                Conversations.Add(view);
            }
            SelectedConversation = Conversations.FirstOrDefault();
            StatusMessage = groups.Count == 0 ? "Máy chủ chưa có hội thoại." : string.Empty;
            if (SelectedConversation is { } selected &&
                _conversationSources.TryGetValue(selected, out var selectedSource))
                await LoadMessagesAsync(selected, selectedSource);
        }
        catch (Exception exception) when (IsExpectedMessagingException(exception))
        {
            StatusMessage = $"Không tải được hội thoại: {exception.Message}";
        }
        finally
        {
            _isLoadingConversations = false;
            _isLoading = false;
            OnPropertyChanged(nameof(DataNotice));
        }
    }

    private async Task LoadMessagesAsync(TeacherConversation view, Conversation source)
    {
        try
        {
            var group = await _messaging.GetChatGroupAsync(source.Id);
            source.Members.Clear();
            foreach (var id in group.MemberAccountIds)
                source.Members.Add(new ConversationMember(
                    id, MessagingApiService.AccountLabel(id), "Tài khoản"));
            var messages = await _messaging.ListChatMessagesAsync(source.Id);
            source.Messages.Clear();
            foreach (var message in messages)
            {
                source.AddMessage(new ConversationMessage(
                    _sentMessageIds.Contains(message.Id)
                        ? TeacherDashboardViewModel.PreviewTeacherId
                        : message.SenderAccountId,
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

    private async Task SendMessageAsync()
    {
        if (SelectedConversation is not { } view ||
            !_conversationSources.TryGetValue(view, out var source) ||
            string.IsNullOrWhiteSpace(MessageText))
            return;

        try
        {
            var messageId = await _messaging.SendMessageAsync(source.Id, MessageText.Trim());
            _sentMessageIds.Add(messageId);
            MessageText = string.Empty;
            await LoadMessagesAsync(view, source);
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
