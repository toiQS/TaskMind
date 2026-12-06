using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Teachers;

public sealed class TeacherConversationsViewModel : ViewModelBase
{
    private readonly ObservableCollection<Conversation> _schoolConversations;
    private readonly Dictionary<Conversation, TeacherConversation> _conversationViews = [];
    private readonly HashSet<Conversation> _observedConversations = [];
    private TeacherConversation? _selectedConversation;
    private string _messageText = string.Empty;
    private bool _isMembersDialogOpen;

    public TeacherConversationsViewModel()
    {
        Conversations = [];
        _schoolConversations = ConversationStore.SchoolConversations;
        _schoolConversations.CollectionChanged += (_, _) => RefreshSchoolConversations();
        RefreshSchoolConversations();
        SendMessageCommand = new RelayCommand(SendMessage, _ => !string.IsNullOrWhiteSpace(MessageText));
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
    public RelayCommand SendMessageCommand { get; }
    public RelayCommand OpenMembersCommand { get; }
    public RelayCommand CloseMembersCommand { get; }
    public bool IsMembersDialogOpen
    {
        get => _isMembersDialogOpen;
        private set => SetProperty(ref _isMembersDialogOpen, value);
    }
    public string DataNotice => "NHÓM, THÀNH VIÊN VÀ TIN NHẮN ĐƯỢC ĐỒNG BỘ TỪ QUẢN TRỊ NHÀ TRƯỜNG · BẢN XEM TRƯỚC";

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

        var time = DateTime.Now.ToString("HH:mm");
        SelectedConversation.SendMessage(content, time);
        MessageText = string.Empty;
    }
}
