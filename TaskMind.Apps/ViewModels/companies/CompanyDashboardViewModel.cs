using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyDashboardViewModel : RoleDashboardViewModel
{
    private static readonly Guid DemoFinanceStaffUserId =
        Guid.Parse("92d68f1a-0f98-4a56-a0e1-e45954c2f101");
    private readonly Dictionary<string, ViewModelBase> _sectionCache = new(StringComparer.Ordinal);
    private readonly Guid _currentUserId;
    private readonly HashSet<Guid> _authorizedFinanceUserIds;
    private CompanyDashboardMenuItem _selectedSection;
    private ViewModelBase _currentSection;

    public CompanyDashboardViewModel(
        Guid? currentUserId = null,
        IEnumerable<Guid>? authorizedFinanceUserIds = null) : base(
        "Quản trị doanh nghiệp",
        "Quản lý dự án, đội ngũ, tuyển dụng và hoạt động của doanh nghiệp.",
        Array.Empty<string>(),
        Array.Empty<DashboardMetric>(),
        Array.Empty<DashboardActivity>(),
        Array.Empty<DashboardShortcut>())
    {
        _currentUserId = currentUserId ?? CompanyInformationViewModel.DemoInitialAdminUserId;
        var grantedUserIds = authorizedFinanceUserIds?.ToHashSet()
            ?? (currentUserId is null ? [DemoFinanceStaffUserId] : []);
        _authorizedFinanceUserIds = grantedUserIds;
        FinancePermissions =
        [
            new(DemoFinanceStaffUserId, "Nguyễn Hoàng Yến", "Quản lý dự án",
                _authorizedFinanceUserIds.Contains(DemoFinanceStaffUserId),
                _currentUserId == CompanyInformationViewModel.DemoInitialAdminUserId, UpdateFinancePermission),
            new(Guid.Parse("92d68f1a-0f98-4a56-a0e1-e45954c2f102"), "Lê Minh Khang", "Kỹ sư phần mềm",
                _authorizedFinanceUserIds.Contains(Guid.Parse("92d68f1a-0f98-4a56-a0e1-e45954c2f102")),
                _currentUserId == CompanyInformationViewModel.DemoInitialAdminUserId, UpdateFinancePermission),
            new(Guid.Parse("92d68f1a-0f98-4a56-a0e1-e45954c2f103"), "Phạm Quốc Bảo", "Thiết kế sản phẩm",
                _authorizedFinanceUserIds.Contains(Guid.Parse("92d68f1a-0f98-4a56-a0e1-e45954c2f103")),
                _currentUserId == CompanyInformationViewModel.DemoInitialAdminUserId, UpdateFinancePermission)
        ];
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
            new("Conversations", "Hội thoại", "C"),
            new("CollaborationRequests", "Lời mời & yêu cầu", "Y"),
            new("Reports", "Báo cáo", "B")
        ];
        if (CanAccessFinancials)
        {
            var reportIndex = Sections.ToList().FindIndex(section => section.Key == "Reports");
            Sections.Insert(reportIndex, new("Financials", "Doanh thu và chi", "₫"));
        }

        _selectedSection = Sections[0];
        _currentSection = CreateSection(_selectedSection.Key);
    }

    public ObservableCollection<CompanyDashboardMenuItem> Sections { get; }
    public ObservableCollection<CompanyFinancePermissionOption> FinancePermissions { get; }
    public bool CanAccessFinancials =>
        _currentUserId == CompanyInformationViewModel.DemoInitialAdminUserId ||
        _authorizedFinanceUserIds.Contains(_currentUserId);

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
            "CollaborationRequests" => new CompanyCollaborationRequestsViewModel(),
            "Financials" when CanAccessFinancials =>
                new CompanyFinancialsViewModel(_currentUserId, CanAccessFinancials, FinancePermissions),
            "Financials" => throw new UnauthorizedAccessException("Bạn chưa được cấp quyền xem doanh thu và chi."),
            "Reports" => new CompanyReportsViewModel(),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Danh mục doanh nghiệp không được hỗ trợ.")
        };

        _sectionCache.Add(key, section);
        return section;
    }

    private void UpdateFinancePermission(Guid userId, bool hasAccess)
    {
        if (_currentUserId != CompanyInformationViewModel.DemoInitialAdminUserId)
            throw new UnauthorizedAccessException("Chỉ quản trị viên khởi tạo ban đầu mới được cấp quyền tài chính.");

        if (hasAccess)
            _authorizedFinanceUserIds.Add(userId);
        else
            _authorizedFinanceUserIds.Remove(userId);
    }
}
