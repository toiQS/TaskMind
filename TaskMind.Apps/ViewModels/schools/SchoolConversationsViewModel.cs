using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Windows.Input;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.Services;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolConversationsViewModel : ViewModelBase
{
    private readonly ConversationMessageViewCollection _selectedMessages;
    private Conversation? _selectedConversation;
    private string _messageText = string.Empty;
    private string _newConversationName = string.Empty;
    private string _statusMessage = string.Empty;

    public SchoolConversationsViewModel()
    {
        Conversations = ConversationStore.SchoolConversations;
        _selectedConversation = Conversations[0];
        _selectedMessages = new ConversationMessageViewCollection(ConversationStore.SchoolAdminId);
        _selectedMessages.SetSource(_selectedConversation);
        CreateConversationCommand = new RelayCommand(_ => CreateConversation());
        SendMessageCommand = new RelayCommand(_ => SendMessage());
        _ = LoadAsync();
    }

    public ObservableCollection<Conversation> Conversations { get; }
    public ObservableCollection<ConversationMessageView> SelectedMessages => _selectedMessages;
    public RelayCommand CreateConversationCommand { get; }
    public RelayCommand SendMessageCommand { get; }
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool HasMessages => SelectedConversation?.Messages.Count > 0;

    public Conversation? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            var previous = _selectedConversation;
            if (SetProperty(ref _selectedConversation, value))
            {
                if (previous is not null)
                    previous.Messages.CollectionChanged -= OnSelectedMessagesChanged;
                if (value is not null)
                    value.Messages.CollectionChanged += OnSelectedMessagesChanged;
                _selectedMessages.SetSource(value);
                OnPropertyChanged(nameof(HasMessages));
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public string MessageText
    {
        get => _messageText;
        set => SetProperty(ref _messageText, value);
    }

    public string NewConversationName
    {
        get => _newConversationName;
        set => SetProperty(ref _newConversationName, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    public string DataNotice { get; private set; } = "Đang tải hội thoại từ API...";

    private void OnSelectedMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        OnPropertyChanged(nameof(HasMessages));

    public sealed record ConversationPage(IReadOnlyList<ConversationResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record ConversationResponse(Guid Id, string? Title, IReadOnlyList<ParticipantResponse>? Participants, string? LastMessage);
    public sealed record ParticipantResponse(Guid Id, string DisplayName, string MemberType);
    public sealed record MessagePage(IReadOnlyList<MessageResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record MessageResponse(Guid Id, Guid ConversationId, Guid SenderAccountId, string Content, DateTimeOffset SentAt, bool IsWithdrawn);

    private async Task LoadAsync()
    {
        var response = await ApiServices.Shared.GetAsync<ConversationPage>("conversations?page=1&pageSize=30");
        if (!response.Succeeded || response.Data is null)
        {
            DataNotice = "KHÔNG THỂ TẢI API; " + response.Message;
            OnPropertyChanged(nameof(DataNotice));
            return;
        }
        Conversations.Clear();
        foreach (var item in response.Data.Items)
        {
            var members = item.Participants?.Select(participant =>
                new ConversationMember(participant.Id, participant.DisplayName, participant.MemberType,
                    participant.MemberType, null, "Thành viên")).ToArray()
                ?? Array.Empty<ConversationMember>();
            var conversation = new Conversation(item.Id, item.Title ?? "Hội thoại", item.LastMessage ?? "Trao đổi nội bộ",
                Array.Empty<ConversationMessage>(), members);
            Conversations.Add(conversation);
        }
        SelectedConversation = Conversations.FirstOrDefault();
        if (SelectedConversation is not null)
            await LoadMessagesAsync(SelectedConversation);
        DataNotice = "DỮ LIỆU HỘI THOẠI TỪ API";
        OnPropertyChanged(nameof(DataNotice));
    }

    private async Task LoadMessagesAsync(Conversation conversation)
    {
        var response = await ApiServices.Shared.GetAsync<MessagePage>(
            $"conversations/{conversation.Id}/messages?page=1&pageSize=50");
        if (!response.Succeeded || response.Data is null)
            return;
        conversation.Messages.Clear();
        foreach (var message in response.Data.Items.OrderBy(item => item.SentAt))
            conversation.Messages.Add(new ConversationMessage(
                message.SenderAccountId, message.SenderAccountId.ToString(), message.Content,
                message.SentAt.ToLocalTime().ToString("HH:mm")));
    }

    private void CreateConversation()
    {
        var name = NewConversationName.Trim();
        if (name.Length == 0)
        {
            StatusMessage = "Vui lòng nhập tên hội thoại.";
            return;
        }
        StatusMessage = "API tạo hội thoại cần danh sách ParticipantIds (GUID) và không có trường chọn thành viên trong màn hình này; chưa gọi API.";
    }

    private void SendMessage()
    {
        _ = SendMessageAsync();
    }

    private async Task SendMessageAsync()
    {
        if (SelectedConversation is null)
            return;

        var content = MessageText.Trim();
        if (content.Length == 0)
            return;
        var response = await ApiServices.Shared.PostAsync<MessageResponse>(
            $"conversations/{SelectedConversation.Id}/messages", new { content });
        if (!response.Succeeded || response.Data is null)
        {
            StatusMessage = "Không thể gửi tin nhắn: " + response.Message;
            return;
        }
        SelectedConversation.AddMessage(new ConversationMessage(
            response.Data.SenderAccountId == Guid.Empty ? ConversationStore.SchoolAdminId : response.Data.SenderAccountId,
            "Quản trị nhà trường", content, DateTime.Now.ToString("HH:mm")));
        MessageText = string.Empty;
        StatusMessage = "Tin nhắn đã được gửi qua API.";
    }
}
