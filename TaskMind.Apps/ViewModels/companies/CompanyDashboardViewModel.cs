using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyDashboardViewModel : RoleDashboardViewModel
{
    private readonly Dictionary<string, ViewModelBase> _sectionCache = new(StringComparer.Ordinal);
    private readonly Guid _currentUserId;
    private CompanyDashboardMenuItem _selectedSection;
    private ViewModelBase _currentSection;

    public CompanyDashboardViewModel(Guid? currentUserId = null) : base(
        "Quản trị doanh nghiệp",
        "Quản lý dự án, đội ngũ, tuyển dụng và hoạt động của doanh nghiệp.",
        Array.Empty<string>(),
        Array.Empty<DashboardMetric>(),
        Array.Empty<DashboardActivity>(),
        Array.Empty<DashboardShortcut>())
    {
        _currentUserId = currentUserId ?? CompanyInformationViewModel.DemoInitialAdminUserId;
        Sections =
        [
            new("Overview", "Tổng quan", "T"),
            new("CompanyInfo", "Thông tin công ty", "C"),
            new("Projects", "Dự án", "D"),
            new("Staff", "Nhân sự", "N"),
            new("Recruitment", "Tuyển dụng", "U"),
            new("Interviews", "Phỏng vấn", "P"),
            new("Contracts", "Hợp đồng", "H"),
            new("Appointments", "Lịch hẹn", "L"),
            new("Conversations", "Hội thoại", "C")
        ];

        _selectedSection = Sections[0];
        _currentSection = CreateSection(_selectedSection.Key);
    }

    public ObservableCollection<CompanyDashboardMenuItem> Sections { get; }

    public CompanyDashboardMenuItem SelectedSection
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
            "Overview" => new CompanyOverviewViewModel(),
            "CompanyInfo" => new CompanyInformationViewModel(_currentUserId),
            "Projects" => new CompanyProjectsViewModel(),
            "Staff" => new CompanyStaffViewModel(),
            "Recruitment" => new CompanyRecruitmentViewModel(),
            "Interviews" => new CompanyInterviewsViewModel(),
            "Contracts" => new CompanyContractsViewModel(),
            "Appointments" => new CompanyAppointmentsViewModel(),
            "Conversations" => new CompanyConversationsViewModel(),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Danh mục doanh nghiệp không được hỗ trợ.")
        };

        _sectionCache.Add(key, section);
        return section;
    }
}
