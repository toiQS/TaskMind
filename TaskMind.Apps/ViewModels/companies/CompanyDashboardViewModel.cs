using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyDashboardViewModel : RoleDashboardViewModel
{
    private static readonly Guid DemoFinanceStaffUserId =
        Guid.Parse("92d68f1a-0f98-4a56-a0e1-e45954c2f101");
    private readonly Dictionary<string, ViewModelBase> _sectionCache = new(StringComparer.Ordinal);
    private readonly Guid _currentUserId;
    private readonly HashSet<Guid> _authorizedFinanceUserIds;
    private readonly HashSet<Guid> _authorizedContractCreatorUserIds;
    private readonly StaffUserContext? _staffUserContext;
    private CompanyDashboardMenuItem _selectedSection;
    private ViewModelBase _currentSection;

    public CompanyDashboardViewModel(
        Guid? currentUserId = null,
        IEnumerable<Guid>? authorizedFinanceUserIds = null,
        StaffUserContext? staffUserContext = null,
        IEnumerable<Guid>? authorizedContractCreatorUserIds = null) : base(
        "Quản trị doanh nghiệp",
        "Quản trị thông tin, phê duyệt và giám sát hoạt động doanh nghiệp.",
        Array.Empty<string>(),
        Array.Empty<DashboardMetric>(),
        Array.Empty<DashboardActivity>(),
        Array.Empty<DashboardShortcut>())
    {
        _currentUserId = currentUserId ?? CompanyInformationViewModel.DemoInitialAdminUserId;
        _staffUserContext = staffUserContext;
        var grantedUserIds = authorizedFinanceUserIds?.ToHashSet()
            ?? (currentUserId is null ? [DemoFinanceStaffUserId] : []);
        _authorizedFinanceUserIds = grantedUserIds;
        _authorizedContractCreatorUserIds = authorizedContractCreatorUserIds?
            .Where(userId => userId != Guid.Empty)
            .ToHashSet() ?? [];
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
        ContractPermissions =
        [
            new(DemoFinanceStaffUserId, "Nguyễn Hoàng Yến", "Quản lý dự án",
                _authorizedContractCreatorUserIds.Contains(DemoFinanceStaffUserId),
                IsInitialCompanyRegistrant, UpdateContractPermission),
            new(Guid.Parse("92d68f1a-0f98-4a56-a0e1-e45954c2f102"), "Lê Minh Khang", "Kỹ sư phần mềm",
                _authorizedContractCreatorUserIds.Contains(Guid.Parse("92d68f1a-0f98-4a56-a0e1-e45954c2f102")),
                IsInitialCompanyRegistrant, UpdateContractPermission),
            new(Guid.Parse("92d68f1a-0f98-4a56-a0e1-e45954c2f103"), "Phạm Quốc Bảo", "Thiết kế sản phẩm",
                _authorizedContractCreatorUserIds.Contains(Guid.Parse("92d68f1a-0f98-4a56-a0e1-e45954c2f103")),
                IsInitialCompanyRegistrant, UpdateContractPermission)
        ];
        Sections =
        [
            new("Overview", "Tổng quan", "T"),
            new("CompanyInfo", "Thông tin công ty", "C"),
            new("Contracts", "Hợp đồng", "H"),
            new("Conversations", "Hội thoại", "C"),
            new("CollaborationRequests", "Lời mời & yêu cầu", "Y"),
            new("Reports", "Báo cáo", "B")
        ];
        if (CanAccessTraining)
            Sections.Insert(4, new("Training", "Duyệt đào tạo", "ĐT"));
        if (CanAccessFinancials)
        {
            var reportIndex = Sections.ToList().FindIndex(section => section.Key == "Reports");
            Sections.Insert(reportIndex, new("Financials", "Doanh thu và chi", "₫"));
        }

        GetOrCreateProjectsViewModel();
        _selectedSection = Sections[0];
        _currentSection = CreateSection(_selectedSection.Key);
    }

    public ObservableCollection<CompanyDashboardMenuItem> Sections { get; }
    public ObservableCollection<CompanyFinancePermissionOption> FinancePermissions { get; }
    public ObservableCollection<CompanyContractPermissionOption> ContractPermissions { get; }
    public bool CanAccessFinancials =>
        _currentUserId == CompanyInformationViewModel.DemoInitialAdminUserId ||
        _authorizedFinanceUserIds.Contains(_currentUserId);
    public bool CanCreateTraining =>
        _staffUserContext is not null &&
        _staffUserContext.DepartmentRole == StaffDepartmentRole.Trainer &&
        _staffUserContext.IsTrainingAssignee;
    public bool CanReviewTraining => IsCompanyAdministrator;
    public bool CanAssignTraining =>
        CanCreateTraining;
    public bool CanAccessTraining =>
        CanCreateTraining || CanReviewTraining || CanAssignTraining;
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
            "Projects" =>
                throw new UnauthorizedAccessException("Quản trị doanh nghiệp không quản lý nghiệp vụ dự án."),
            "Training" when CanAccessTraining =>
                new CompanyTrainingViewModel(
                    GetOrCreateProjectsViewModel().Projects,
                    IsCompanyAdministrator ? "Quản trị doanh nghiệp" : _staffUserContext!.Name,
                    CanCreateTraining,
                    CanReviewTraining,
                    CanAssignTraining),
            "Training" =>
                throw new UnauthorizedAccessException("Bạn chưa được cấp quyền xem, duyệt hoặc phân công chương trình đào tạo."),
            "Staff" =>
                throw new UnauthorizedAccessException("Hồ sơ nhân sự thuộc phạm vi quản lý của HR."),
            "Contracts" => new CompanyContractsViewModel(
                IsInitialCompanyRegistrant || _staffUserContext is null ? _currentUserId : Guid.Empty,
                _authorizedContractCreatorUserIds,
                ContractPermissions),
            "Appointments" =>
                throw new UnauthorizedAccessException("Lịch vận hành thuộc phạm vi PM và HR."),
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

    private bool IsCompanyAdministrator => _staffUserContext is null;
    private bool IsInitialCompanyRegistrant =>
        _staffUserContext is null &&
        _currentUserId == CompanyInformationViewModel.DemoInitialAdminUserId;

    private CompanyProjectsViewModel GetOrCreateProjectsViewModel()
    {
        if (_sectionCache.TryGetValue("Projects", out var cachedSection))
            return (CompanyProjectsViewModel)cachedSection;

        var projects = new CompanyProjectsViewModel();
        _sectionCache.Add("Projects", projects);
        return projects;
    }

    private void UpdateFinancePermission(Guid userId, bool hasAccess)
    {
        if (!IsInitialCompanyRegistrant)
            throw new UnauthorizedAccessException("Chỉ quản trị viên khởi tạo ban đầu mới được cấp quyền tài chính.");

        if (hasAccess)
            _authorizedFinanceUserIds.Add(userId);
        else
            _authorizedFinanceUserIds.Remove(userId);
    }

    private void UpdateContractPermission(Guid userId, bool hasAccess)
    {
        if (!IsInitialCompanyRegistrant)
            throw new UnauthorizedAccessException("Chỉ người đăng ký công ty mới được cấp quyền khởi tạo hợp đồng.");

        if (!ContractPermissions.Any(option => option.UserId == userId))
            throw new ArgumentException("Không tìm thấy nhân sự được cấp quyền hợp đồng.", nameof(userId));

        if (hasAccess)
            _authorizedContractCreatorUserIds.Add(userId);
        else
            _authorizedContractCreatorUserIds.Remove(userId);
    }
}
