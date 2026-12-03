using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels.Schools;

namespace TaskMind.Apps.ViewModels.Teachers;

public sealed class TeacherDashboardViewModel : RoleDashboardViewModel
{
    public const string PreviewTeacherId = "teacher-minh";
    public const string PreviewTeacherName = "Cô Minh";

    private readonly Dictionary<string, ViewModelBase> _sectionCache = new(StringComparer.Ordinal);
    private TeacherSectionMenuItem _selectedSection = null!;
    private ViewModelBase _currentSection = null!;

    public TeacherDashboardViewModel() : base(
        "Giảng viên",
        "Quản lý lớp học, lịch giảng dạy, bài đánh giá và trao đổi với học viên.",
        Array.Empty<string>(),
        Array.Empty<DashboardMetric>(),
        Array.Empty<DashboardActivity>(),
        Array.Empty<DashboardShortcut>())
    {
        Sections =
        [
            new("Overview", "Tổng quan", "T"),
            new("Classes", "Lớp học", "L"),
            new("Students", "Học viên", "HV"),
            new("Nominations", "Đề cử học viên", "ĐC"),
            new("Schedule", "Lịch trình", "C"),
            new("Assessments", "Bài đánh giá & kỹ năng", "Đ"),
            new("Conversations", "Hội thoại", "H")
        ];
        _selectedSection = Sections[0];
        _currentSection = CreateSection(_selectedSection.Key);
    }

    public ObservableCollection<TeacherSectionMenuItem> Sections { get; }

    public TeacherSectionMenuItem SelectedSection
    {
        get => _selectedSection;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (!SetProperty(ref _selectedSection, value))
                return;

            CurrentSection = CreateSection(value.Key);
        }
    }

    public ViewModelBase CurrentSection
    {
        get => _currentSection;
        private set => SetProperty(ref _currentSection, value);
    }

    private ViewModelBase CreateSection(string key)
    {
        if (_sectionCache.TryGetValue(key, out var cachedSection))
            return cachedSection;

        ViewModelBase section = key switch
        {
            "Overview" => new TeacherOverviewViewModel(),
            "Classes" => new TeacherClassesViewModel(),
            "Students" => new TeacherStudentsViewModel(),
            "Nominations" => new TeacherNominationsViewModel(),
            "Schedule" => new TeacherScheduleViewModel(),
            "Assessments" => new TeacherAssessmentManagementViewModel(),
            "Conversations" => new TeacherConversationsViewModel(),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Danh mục giảng viên không được hỗ trợ.")
        };

        _sectionCache.Add(key, section);
        return section;
    }
}

public sealed class TeacherOverviewViewModel : ViewModelBase
{
    public TeacherOverviewViewModel()
    {
        Metrics =
        [
            new("Lớp đang phụ trách", "4", "2 lớp có lịch trong tuần", "L"),
            new("Học viên", "126", "Đang theo học", "H"),
            new("Bài chờ chấm", "9", "Từ 3 bài đánh giá", "Đ"),
            new("Yêu cầu kỹ năng", "3", "Đang chờ phản hồi", "N")
        ];
        Activities =
        [
            new("Bài kiểm tra .NET", "Lớp Lập trình .NET · 6 bài nộp mới", "Chờ chấm", "20 phút trước"),
            new("Yêu cầu nâng cấp kỹ năng", "Trần Minh · C# trung cấp", "Chờ xem xét", "1 giờ trước"),
            new("Lớp UI/UX căn bản", "Lịch giảng dạy · 14:00", "Sắp diễn ra", "Hôm nay")
        ];
    }

    public ObservableCollection<TeacherMetric> Metrics { get; }
    public ObservableCollection<TeacherActivity> Activities { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
}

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
