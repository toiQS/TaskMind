using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.Services;

namespace TaskMind.Apps.ViewModels.Teachers;

public sealed class TeacherConversationsViewModel : ViewModelBase
{
    private readonly ObservableCollection<Conversation> _schoolConversations;
    private readonly Dictionary<Conversation, TeacherConversation> _conversationViews = [];
    private readonly HashSet<Conversation> _observedConversations = [];
    private TeacherConversation? _selectedConversation;
    private string _messageText = string.Empty;
    private bool _isMembersDialogOpen;
    private string _statusMessage = string.Empty;

    public TeacherConversationsViewModel()
    {
        Conversations = [];
        _schoolConversations = ConversationStore.SchoolConversations;
        _schoolConversations.CollectionChanged += (_, _) => RefreshSchoolConversations();
        RefreshSchoolConversations();
        SendMessageCommand = new RelayCommand(SendMessage, _ => !string.IsNullOrWhiteSpace(MessageText));
        OpenMembersCommand = new RelayCommand(_ => IsMembersDialogOpen = true);
        CloseMembersCommand = new RelayCommand(_ => IsMembersDialogOpen = false);
        _ = LoadAsync();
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
    public RelayCommand SendMessageCommand { get; }
    public RelayCommand OpenMembersCommand { get; }
    public RelayCommand CloseMembersCommand { get; }
    public bool IsMembersDialogOpen
    {
        get => _isMembersDialogOpen;
        private set => SetProperty(ref _isMembersDialogOpen, value);
    }
    public string DataNotice { get; private set; } = "Đang tải hội thoại từ API...";
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public sealed record ConversationPage(IReadOnlyList<ConversationResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record ConversationResponse(Guid Id, string? Title, IReadOnlyList<object>? Participants, string? LastMessage);

    private async Task LoadAsync()
    {
        var response = await ApiServices.Shared.GetAsync<ConversationPage>("conversations?page=1&pageSize=30");
        if (!response.Succeeded || response.Data is null)
        {
            DataNotice = "KHÔNG THỂ TẢI API; " + response.Message;
            OnPropertyChanged(nameof(DataNotice));
            return;
        }
        DataNotice = "Đã tải danh sách hội thoại/API; binding đang thiếu conversationId để gửi tin trong model TeacherConversation.";
        OnPropertyChanged(nameof(DataNotice));
    }

    private void RefreshSchoolConversations()
    {
        foreach (var conversation in _schoolConversations)
        {
            if (_observedConversations.Add(conversation))
                conversation.Members.CollectionChanged += (_, _) => RefreshSchoolConversations();
        }

        var relevant = _schoolConversations
            .Where(conversation => conversation.Members.Any(member =>
                member.Id == TeacherDashboardViewModel.PreviewTeacherId))
            .Select(conversation =>
            {
                if (!_conversationViews.TryGetValue(conversation, out var view))
                {
                    view = new TeacherConversation(
                        conversation, TeacherDashboardViewModel.PreviewTeacherId,
                        TeacherDashboardViewModel.PreviewTeacherName);
                    _conversationViews.Add(conversation, view);
                }
                return view;
            })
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

    private void SendMessage(object? _)
    {
        if (SelectedConversation is null)
            return;

        var content = MessageText.Trim();
        if (content.Length == 0)
            return;
        StatusMessage = "API gửi tin nhắn cần conversationId; binding TeacherConversation hiện không lưu mã hội thoại API.";
    }
}
