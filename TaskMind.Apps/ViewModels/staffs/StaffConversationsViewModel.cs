using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffConversationsViewModel : ViewModelBase
{
    private Guid _currentStaffId;
    private ConversationMessageViewCollection _selectedMessages = new(Guid.Empty);
    private Conversation? _selectedConversation;
    private string _messageText = string.Empty;
    private bool _isMembersPanelOpen;
    private string _dataNotice = "Đang tải hội thoại từ API...";

    public StaffConversationsViewModel()
    {
        Conversations = [];
        SendMessageCommand = new RelayCommand(_ => _ = SendMessageAsync());
        ToggleMembersPanelCommand = new RelayCommand(_ => IsMembersPanelOpen = !IsMembersPanelOpen);
        _ = LoadAsync();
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
            {
                previous.Messages.CollectionChanged -= OnSelectedMessagesChanged;
                previous.Members.CollectionChanged -= OnSelectedMembersChanged;
            }
            if (value is not null)
            {
                value.Messages.CollectionChanged += OnSelectedMessagesChanged;
                value.Members.CollectionChanged += OnSelectedMembersChanged;
            }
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
    public int SelectedMemberCount => SelectedConversation?.Members.Count ?? 0;
    public RelayCommand SendMessageCommand { get; }
    public RelayCommand ToggleMembersPanelCommand { get; }
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }

    private async Task LoadAsync()
    {
        try
        {
            var profile = await ApiServices.Shared.GetAsync<ProfileResponse>("me/profile");
            if (profile.Succeeded && profile.Data is not null)
            {
                _currentStaffId = profile.Data.UserId;
                _selectedMessages = new ConversationMessageViewCollection(_currentStaffId);
                OnPropertyChanged(nameof(SelectedMessages));
            }

            var response = await ApiServices.Shared.GetAsync<ConversationPage>("conversations?page=1&pageSize=30");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Conversations.Clear();
            foreach (var item in response.Data.Items)
            {
                Conversations.Add(new Conversation(
                    item.Id,
                    item.Title,
                    "Hội thoại",
                    [],
                    item.Participants.Select(participant => new ConversationMember(
                        participant.UserId, participant.DisplayName, participant.Role))));
            }
            SelectedConversation = Conversations.FirstOrDefault();
            if (SelectedConversation is not null)
                await LoadMessagesAsync(SelectedConversation);
            DataNotice = "Hội thoại được tải từ API; API chỉ trả tên tổng quát và thông tin thành viên giới hạn.";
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

    private void OnSelectedMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasMessages));
        OnPropertyChanged(nameof(HasNoMessages));
    }

    private void OnSelectedMembersChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        OnPropertyChanged(nameof(SelectedMemberCount));

    private async Task LoadMessagesAsync(Conversation conversation)
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<MessagePage>(
                $"conversations/{conversation.Id:D}/messages?page=1&pageSize=100");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            conversation.Messages.Clear();
            foreach (var message in response.Data.Items)
            {
                var sender = conversation.Members.FirstOrDefault(member => member.Id == message.SenderId)?.Name ?? "Thành viên";
                conversation.AddMessage(new(
                    message.SenderId, sender, message.Content, message.SentAt.LocalDateTime.ToString("HH:mm")));
            }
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
        if (SelectedConversation is not { } conversation)
            return;

        var content = MessageText.Trim();
        if (content.Length == 0)
            return;

        try
        {
            var response = await ApiServices.Shared.PostAsync<MessageResponse>(
                $"conversations/{conversation.Id:D}/messages",
                new { content });
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            conversation.AddMessage(new(
                _currentStaffId, "Bạn", response.Data.Content, response.Data.SentAt.LocalDateTime.ToString("HH:mm")));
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

    public sealed record ProfileResponse(Guid UserId);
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

