using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserConversationsViewModel : ViewModelBase
{
    private UserConversation? _selectedConversation;
    private string _messageText = string.Empty;
    private string _selectedTab = "Messages";
    private readonly Dictionary<UserConversation, Guid> _conversationIds = new(ReferenceEqualityComparer.Instance);
    private string _dataNotice = "Đang tải hội thoại từ API...";

    public UserConversationsViewModel()
    {
        Conversations = [];
        _selectedConversation = Conversations.FirstOrDefault();
        SendMessageCommand = new RelayCommand(_ => _ = SendMessageAsync(),
            _ => !string.IsNullOrWhiteSpace(MessageText));
        SelectConversationCommand = new RelayCommand(conversation =>
        {
            if (conversation is UserConversation selected && Conversations.Contains(selected))
            {
                SelectedConversation = selected;
                _ = LoadMessagesAsync(selected);
            }
        });
        SelectTabCommand = new RelayCommand(tab =>
        {
            if (tab is string value)
            {
                _selectedTab = value;
                OnPropertyChanged(nameof(IsMessagesSelected));
                OnPropertyChanged(nameof(IsMembersSelected));
            }
        });
        _ = LoadAsync();
    }

    public ObservableCollection<UserConversation> Conversations { get; }
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }
    public RelayCommand SendMessageCommand { get; }
    public RelayCommand SelectTabCommand { get; }
    public RelayCommand SelectConversationCommand { get; }
    public bool IsMessagesSelected => _selectedTab == "Messages";
    public bool IsMembersSelected => _selectedTab == "Members";
    public UserConversation? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            if (SetProperty(ref _selectedConversation, value))
                OnPropertyChanged(nameof(HasSelectedConversation));
        }
    }
    public bool HasSelectedConversation => SelectedConversation is not null;
    public string MessageText
    {
        get => _messageText;
        set => SetProperty(ref _messageText, value);
    }

    private async Task LoadAsync()
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<ConversationPage>("conversations?page=1&pageSize=30");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Conversations.Clear();
            _conversationIds.Clear();
            foreach (var item in response.Data.Items)
            {
                var conversation = new UserConversation(
                    item.Title,
                    "Hội thoại",
                    item.Participants.Select(participant => new UserConversationMember(
                        participant.DisplayName, participant.Role)),
                    []);
                Conversations.Add(conversation);
                _conversationIds[conversation] = item.Id;
            }

            SelectedConversation = Conversations.FirstOrDefault();
            if (SelectedConversation is not null)
                await LoadMessagesAsync(SelectedConversation);
            DataNotice = "Hội thoại được tải từ API; API chỉ trả tên tổng quát và mã tài khoản cho thành viên.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải hội thoại đã hết thời gian chờ.";
        }
    }

    private async Task LoadMessagesAsync(UserConversation conversation)
    {
        if (!_conversationIds.TryGetValue(conversation, out var conversationId))
            return;
        try
        {
            var response = await ApiServices.Shared.GetAsync<MessagePage>(
                $"conversations/{conversationId:D}/messages?page=1&pageSize=100");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            conversation.Messages.Clear();
            foreach (var message in response.Data.Items)
                conversation.Messages.Add(new("Thành viên", message.Content, message.SentAt.LocalDateTime));
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải tin nhắn đã hết thời gian chờ.";
        }
    }

    private async Task SendMessageAsync()
    {
        if (SelectedConversation is null || string.IsNullOrWhiteSpace(MessageText) ||
            !_conversationIds.TryGetValue(SelectedConversation, out var conversationId))
            return;
        var content = MessageText.Trim();
        try
        {
            var response = await ApiServices.Shared.PostAsync<MessageResponse>(
                $"conversations/{conversationId:D}/messages",
                new { content });
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            SelectedConversation.Messages.Add(new("Bạn", response.Data.Content, response.Data.SentAt.LocalDateTime));
            MessageText = string.Empty;
            DataNotice = response.Message;
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu gửi tin nhắn đã hết thời gian chờ.";
        }
    }

    public sealed record ConversationPage(
        IReadOnlyList<ConversationResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record ConversationResponse(
        Guid Id, string Title, IReadOnlyList<ParticipantResponse> Participants, DateTimeOffset? LastMessageAt);
    public sealed record ParticipantResponse(Guid UserId, string DisplayName, string Role);
    public sealed record MessagePage(
        IReadOnlyList<MessageResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record MessageResponse(
        Guid Id, Guid ConversationId, Guid SenderId, string Content, DateTimeOffset SentAt, bool IsWithdrawn);
}
