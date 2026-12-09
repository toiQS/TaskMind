using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Windows.Input;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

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

    public string DataNotice => "HỘI THOẠI MINH HỌA · TIN NHẮN CHƯA GỬI LÊN API";

    private void OnSelectedMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        OnPropertyChanged(nameof(HasMessages));

    private void CreateConversation()
    {
        var name = NewConversationName.Trim();
        if (name.Length == 0)
        {
            StatusMessage = "Vui lòng nhập tên hội thoại.";
            return;
        }

        var conversation = new Conversation(
            Guid.NewGuid(),
            name,
            "Trao đổi nội bộ · Nhà trường",
            Array.Empty<ConversationMessage>(),
            [new(ConversationStore.TeacherMinhId, "Cô Minh", "Giảng viên", "Giảng viên", null, "Thành viên")]);
        Conversations.Insert(0, conversation);
        SelectedConversation = conversation;
        NewConversationName = string.Empty;
        StatusMessage = $"Đã tạo hội thoại “{name}” trong bản xem trước.";
    }

    private void SendMessage()
    {
        if (SelectedConversation is null)
            return;

        var content = MessageText.Trim();
        if (content.Length == 0)
            return;

        SelectedConversation.AddMessage(
            new ConversationMessage(
                ConversationStore.SchoolAdminId, "Quản trị nhà trường", content, DateTime.Now.ToString("HH:mm")));
        MessageText = string.Empty;
        StatusMessage = "Tin nhắn đã được thêm vào bản xem trước.";
    }
}
