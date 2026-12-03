using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Teachers;

public sealed class TeacherDashboardViewModel : RoleDashboardViewModel
{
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
    private TeacherConversation _selectedConversation = null!;
    private string _messageText = string.Empty;
    private bool _isMembersDialogOpen;

    public TeacherConversationsViewModel()
    {
        Conversations =
        [
            new("Lớp Lập trình .NET", "4 thành viên · Khóa học", "Em đã nộp bài thực hành LINQ.", "10:42", 2,
            [
                new("Nguyễn Hoàng Yến", "Giảng viên", "Phụ trách lớp"),
                new("Nguyễn Minh Anh", "Học viên", "HV001"),
                new("Trần Quốc Minh", "Học viên", "HV012"),
                new("Trần Quốc Bảo", "Học viên", "HV018")
            ],
            [
                new("Cô Nguyễn Hoàng Yến", "Chào cả lớp, buổi học hôm nay chúng ta sẽ cùng xem lại LINQ.", "09:15", true),
                new("Nguyễn Minh Anh", "Cô cho em hỏi phần lọc dữ liệu có cần xử lý giá trị null không ạ?", "10:18", false),
                new("Cô Nguyễn Hoàng Yến", "Có nhé, mình sẽ xem các trường hợp đó trong phần thực hành.", "10:26", true),
                new("Trần Quốc Minh", "Em đã nộp bài thực hành LINQ.", "10:42", false)
            ]),
            new("Lớp UI/UX căn bản", "3 thành viên · Khóa học", "Cảm ơn cô, em đã cập nhật prototype.", "Hôm qua", 1,
            [
                new("Nguyễn Hoàng Yến", "Giảng viên", "Phụ trách lớp"),
                new("Phạm Ngọc Lan", "Học viên", "HV024"),
                new("Võ Ngọc Mai", "Học viên", "HV026")
            ],
            [
                new("Cô Nguyễn Hoàng Yến", "Mọi người nhớ gửi prototype trước buổi học tiếp theo nhé.", "Hôm qua, 15:10", true),
                new("Phạm Ngọc Lan", "Cảm ơn cô, em đã cập nhật prototype.", "Hôm qua, 16:02", false)
            ]),
            new("Trao đổi giảng viên", "3 thành viên · Nhóm nội bộ", "Đã cập nhật lịch học tuần tới.", "Thứ Hai", 0,
            [
                new("Nguyễn Hoàng Yến", "Giảng viên", "Thành viên"),
                new("Lê Thu Hà", "Giảng viên", "Điều phối lịch"),
                new("Cô Minh", "Giảng viên", "Thành viên")
            ],
            [
                new("Lê Thu Hà", "Đã cập nhật lịch học tuần tới.", "Thứ Hai, 08:30", false)
            ])
        ];
        _selectedConversation = Conversations[0];
        SendMessageCommand = new RelayCommand(SendMessage, _ => !string.IsNullOrWhiteSpace(MessageText));
        OpenMembersCommand = new RelayCommand(_ => IsMembersDialogOpen = true);
        CloseMembersCommand = new RelayCommand(_ => IsMembersDialogOpen = false);
    }

    public ObservableCollection<TeacherConversation> Conversations { get; }
    public TeacherConversation SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetProperty(ref _selectedConversation, value);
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
    public RelayCommand SendMessageCommand { get; }
    public RelayCommand OpenMembersCommand { get; }
    public RelayCommand CloseMembersCommand { get; }
    public bool IsMembersDialogOpen
    {
        get => _isMembersDialogOpen;
        private set => SetProperty(ref _isMembersDialogOpen, value);
    }
    public string DataNotice => "DỮ LIỆU MINH HỌA · TIN NHẮN CHỈ LƯU TRONG PHIÊN XEM TRƯỚC";

    private void SendMessage(object? _)
    {
        var content = MessageText.Trim();
        if (content.Length == 0)
            return;

        var time = DateTime.Now.ToString("HH:mm");
        SelectedConversation.Messages.Add(
            new("Cô Nguyễn Hoàng Yến", content, time, true));
        SelectedConversation.LastMessage = content;
        SelectedConversation.LastMessageTime = time;
        MessageText = string.Empty;
    }
}
