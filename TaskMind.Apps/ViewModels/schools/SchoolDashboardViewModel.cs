using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolDashboardViewModel : RoleDashboardViewModel
{
    public static readonly Guid DemoInitialAdminUserId =
        Guid.Parse("da32768c-61c7-4e31-b661-1d485a80f147");

    private readonly Dictionary<string, ViewModelBase> _sectionCache = new(StringComparer.Ordinal);
    private readonly Guid _currentUserId;
    private SchoolMenuItem _selectedSection;
    private ViewModelBase _currentSection;

    private readonly Guid _organizationId;

    public SchoolDashboardViewModel(Guid currentUserId, Guid organizationId) : base(
        "Quản trị trường học",
        "Quản lý hoạt động và các nguồn lực của nhà trường.",
        Array.Empty<string>(),
        Array.Empty<DashboardMetric>(),
        Array.Empty<DashboardActivity>(),
        Array.Empty<DashboardShortcut>())
    {
        if (currentUserId == Guid.Empty)
            throw new ArgumentException("Tài khoản hiện tại không hợp lệ.", nameof(currentUserId));
        if (organizationId == Guid.Empty)
            throw new ArgumentException("Nhà trường hiện tại không hợp lệ.", nameof(organizationId));
        _currentUserId = currentUserId;
        _organizationId = organizationId;
        Sections =
        [
            new("Overview", "Tổng quan", "T"),
            new("SchoolInfo", "Thông tin nhà trường", "T"),
            new("Departments", "Phòng ban", "P"),
            new("Classes", "Lớp học", "L"),
            new("Schedule", "Lịch & đăng ký môn", "L"),
            new("Nominations", "Đề cử học viên", "ĐC"),
            new("Students", "Học viên", "HV"),
            new("Subjects", "Bộ môn", "B"),
            new("Conversations", "Hội thoại", "H")
        ];
        _selectedSection = Sections[0];
        _currentSection = CreateSection(_selectedSection.Key);
    }

    public ObservableCollection<SchoolMenuItem> Sections { get; }

    public SchoolMenuItem SelectedSection
    {
        get => _selectedSection;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (SetProperty(ref _selectedSection, value))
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
            "Overview" => new SchoolOverviewViewModel(),
            "SchoolInfo" => new SchoolInformationViewModel(_currentUserId, _organizationId),
            "Departments" => new SchoolDepartmentsViewModel(),
            "Classes" => new SchoolClassesViewModel(),
            "Schedule" => new SchoolScheduleViewModel(_organizationId),
            "Nominations" => new SchoolNominationsViewModel(_organizationId),
            "Students" => new SchoolStudentsViewModel(),
            "Subjects" => new SchoolSubjectsViewModel(),
            "Conversations" => new SchoolConversationsViewModel(),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Danh mục trường học không được hỗ trợ.")
        };

        _sectionCache.Add(key, section);
        return section;
    }
}
