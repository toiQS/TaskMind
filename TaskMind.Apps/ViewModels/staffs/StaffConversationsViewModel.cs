using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffConversationsViewModel : ViewModelBase
{
    private static readonly Guid CurrentStaffId = ConversationStore.StaffYenId;
    private readonly ObservableCollection<Conversation> _companyConversations;
    private readonly ConversationMessageViewCollection _selectedMessages;
    private Conversation? _selectedConversation;
    private string _messageText = string.Empty;
    private bool _isMembersPanelOpen;

    public StaffConversationsViewModel()
    {
        _companyConversations = ConversationStore.CompanyConversations;
        Conversations = [];
        _selectedMessages = new ConversationMessageViewCollection(CurrentStaffId);
        _companyConversations.CollectionChanged += OnCompanyConversationsChanged;
        RefreshConversations();
        SendMessageCommand = new RelayCommand(_ => SendMessage());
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
    public int SelectedMemberCount => SelectedConversation?.Members.Count ?? 0;
    public RelayCommand SendMessageCommand { get; }
    public RelayCommand ToggleMembersPanelCommand { get; }
    public string DataNotice => "HỘI THOẠI DÙNG CHUNG VỚI DOANH NGHIỆP · BẢN XEM TRƯỚC";

    private void OnCompanyConversationsChanged(object? sender, NotifyCollectionChangedEventArgs e) =>
        RefreshConversations();

    private void RefreshConversations()
    {
        var relevant = _companyConversations
            .Where(conversation => conversation.Members.Any(member => member.Id == CurrentStaffId))
            .ToArray();

        for (var index = 0; index < relevant.Length; index++)
        {
            var currentIndex = Conversations.IndexOf(relevant[index]);
            if (currentIndex < 0)
                Conversations.Insert(index, relevant[index]);
            else if (currentIndex != index)
                Conversations.Move(currentIndex, index);
        }

        while (Conversations.Count > relevant.Length)
            Conversations.RemoveAt(Conversations.Count - 1);

        if (SelectedConversation is null || !Conversations.Contains(SelectedConversation))
            SelectedConversation = Conversations.FirstOrDefault();
    }

    private void OnSelectedMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasMessages));
        OnPropertyChanged(nameof(HasNoMessages));
    }

    private void SendMessage()
    {
        if (SelectedConversation is not { } conversation)
            return;

        var content = MessageText.Trim();
        if (content.Length == 0)
            return;

        conversation.AddMessage(new ConversationMessage(
            CurrentStaffId, "Nguyễn Hoàng Yến", content, DateTime.Now.ToString("HH:mm")));
        MessageText = string.Empty;
    }
}

