using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Teachers;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Teachers;

public sealed class TeacherDashboardViewModel : RoleDashboardViewModel
{
    public static Guid PreviewTeacherId => ConversationStore.TeacherMinhId;
    public const string PreviewTeacherName = "Cô Minh";

    private readonly Dictionary<string, ViewModelBase> _sectionCache = new(StringComparer.Ordinal);
    private readonly Guid _teacherId;
    private readonly Guid _schoolId;
    private TeacherSectionMenuItem _selectedSection = null!;
    private ViewModelBase _currentSection = null!;

    public TeacherDashboardViewModel() : this(Guid.Empty, Guid.Empty)
    {
    }

    public TeacherDashboardViewModel(Guid teacherId, Guid schoolId) : base(
        "Giáo viên",
        "Quản lý lớp học, lịch giảng dạy, bài đánh giá và trao đổi với học viên.",
        Array.Empty<string>(),
        Array.Empty<DashboardMetric>(),
        Array.Empty<DashboardActivity>(),
        Array.Empty<DashboardShortcut>())
    {
        _teacherId = teacherId;
        _schoolId = schoolId;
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
            "Nominations" => new TeacherNominationsViewModel(_teacherId, _schoolId),
            "Schedule" => new TeacherScheduleViewModel(),
            "Assessments" => new TeacherAssessmentManagementViewModel(),
            "Conversations" => new TeacherConversationsViewModel(),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Danh mục giảng viên không được hỗ trợ.")
        };

        _sectionCache.Add(key, section);
        return section;
    }
}

