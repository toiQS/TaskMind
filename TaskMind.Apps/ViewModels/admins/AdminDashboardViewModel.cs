using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Admins;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminDashboardViewModel : RoleDashboardViewModel
{
    private readonly Dictionary<string, ViewModelBase> _sectionCache = new(StringComparer.Ordinal);
    private readonly AdminServicePackageWorkspace _packageWorkspace = new();
    private AdminDashboardMenuItem _selectedSection;
    private ViewModelBase _currentSection;

    public AdminDashboardViewModel() : base(
        "Quản trị hệ thống",
        "Theo dõi tình hình chung, phê duyệt tổ chức và vận hành nền tảng.",
        Array.Empty<string>(),
        Array.Empty<DashboardMetric>(),
        Array.Empty<DashboardActivity>(),
        Array.Empty<DashboardShortcut>())
    {
        Sections =
        [
            new("Overview", "Tổng quan", "T"),
            new("Accounts", "Tài khoản", "A"),
            new("Organizations", "Tổ chức", "O"),
            new("Projects", "Dự án", "D"),
            new("Assessments", "Kiểm tra", "K"),
            new("Skills", "Kỹ năng", "K"),
            new("Billing", "Hóa đơn", "H"),
            new("ServicePackages", "Gói dịch vụ", "G"),
            new("Conversations", "Hội thoại", "C"),
            new("Moderation", "Kiểm duyệt", "M")
        ];

        _selectedSection = Sections[0];
        _currentSection = CreateSection(_selectedSection.Key);
    }

    public ObservableCollection<AdminDashboardMenuItem> Sections { get; }

    public AdminDashboardMenuItem SelectedSection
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
            "Overview" => new AdminOverviewViewModel(),
            "Accounts" => new AdminAccountsViewModel(),
            "Organizations" => new AdminOrganizationsViewModel(_packageWorkspace),
            "Projects" => new AdminProjectsViewModel(),
            "Assessments" => new AdminAssessmentsViewModel(),
            "Skills" => new AdminSkillsViewModel(),
            "Billing" => new AdminBillingViewModel(),
            "ServicePackages" => new AdminServicePackagesViewModel(_packageWorkspace),
            "Conversations" => new AdminConversationsViewModel(),
            "Moderation" => new AdminModerationViewModel(),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Danh mục Admin không được hỗ trợ.")
        };

        _sectionCache.Add(key, section);
        return section;
    }
}
