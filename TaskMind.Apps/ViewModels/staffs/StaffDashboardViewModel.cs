using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffDashboardViewModel : RoleDashboardViewModel
{
    private readonly Dictionary<string, ViewModelBase> _sectionCache = new(StringComparer.Ordinal);
    private readonly StaffUserContext _currentUser;
    private StaffSectionMenuItem _selectedSection;
    private ViewModelBase _currentSection;

    public StaffDashboardViewModel(StaffPositionLevel positionLevel = StaffPositionLevel.Manager) : base(
        "Nhân viên doanh nghiệp",
        "Theo dõi dự án, cơ hội nghề nghiệp, hội thoại và hồ sơ cá nhân.",
        Array.Empty<string>(),
        Array.Empty<DashboardMetric>(),
        Array.Empty<DashboardActivity>(),
        Array.Empty<DashboardShortcut>())
    {
        if (!Enum.IsDefined(positionLevel))
            throw new ArgumentOutOfRangeException(nameof(positionLevel), positionLevel, "Cấp bậc nhân sự không được hỗ trợ.");

        _currentUser = new(
            "Nguyễn Hoàng Yến",
            "yen.nguyen@example.com",
            GetPositionTitle(positionLevel),
            positionLevel,
            "Công ty GreenTech");
        Sections =
        [
            new("Overview", "Tổng quan", "T"),
            new("Projects", "Dự án", "D"),
            new("Recruitment", "Tuyển dụng", "U"),
            new("Conversations", "Hội thoại", "H"),
            new("Profile", "Hồ sơ", "H")
        ];
        _selectedSection = Sections[0];
        _currentSection = CreateSection(_selectedSection.Key);
    }

    public ObservableCollection<StaffSectionMenuItem> Sections { get; }

    public StaffSectionMenuItem SelectedSection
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
            "Overview" => new StaffOverviewViewModel(),
            "Projects" => new StaffProjectsViewModel(_currentUser),
            "Recruitment" => new StaffRecruitmentViewModel(_currentUser),
            "Conversations" => new StaffConversationsViewModel(),
            "Profile" => new StaffProfileViewModel(_currentUser),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Danh mục nhân viên không được hỗ trợ.")
        };

        _sectionCache.Add(key, section);
        return section;
    }

    private static string GetPositionTitle(StaffPositionLevel positionLevel) => positionLevel switch
    {
        StaffPositionLevel.Staff => "Nhân viên",
        StaffPositionLevel.TeamLead => "Trưởng nhóm",
        StaffPositionLevel.Manager => "Quản lý dự án",
        StaffPositionLevel.Director => "Giám đốc",
        StaffPositionLevel.Executive => "Ban điều hành",
        _ => throw new ArgumentOutOfRangeException(nameof(positionLevel), positionLevel, "Cấp bậc nhân sự không được hỗ trợ.")
    };
}
