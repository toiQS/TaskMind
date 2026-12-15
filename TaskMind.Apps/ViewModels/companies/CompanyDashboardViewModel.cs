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
    private readonly Guid _organizationId;
    private readonly HashSet<Guid> _authorizedFinanceUserIds;
    private readonly HashSet<Guid> _authorizedContractCreatorUserIds;
    private readonly StaffUserContext? _staffUserContext;
    private CompanyDashboardMenuItem _selectedSection;
    private ViewModelBase _currentSection;

    public CompanyDashboardViewModel(
        Guid currentUserId,
        Guid organizationId,
        IEnumerable<Guid>? authorizedFinanceUserIds = null,
        StaffUserContext? staffUserContext = null,
        IEnumerable<Guid>? authorizedContractCreatorUserIds = null) : base(
        "Quản trị doanh nghiệp",
        "Quản lý dự án, đội ngũ, tuyển dụng và hoạt động của doanh nghiệp.",
        Array.Empty<string>(),
        Array.Empty<DashboardMetric>(),
        Array.Empty<DashboardActivity>(),
        Array.Empty<DashboardShortcut>())
    {
        if (currentUserId == Guid.Empty)
            throw new ArgumentException("Tài khoản hiện tại không hợp lệ.", nameof(currentUserId));
        if (organizationId == Guid.Empty)
            throw new ArgumentException("Công ty hiện tại không hợp lệ.", nameof(organizationId));
        _currentUserId = currentUserId;
        _organizationId = organizationId;
        _staffUserContext = staffUserContext;
        var grantedUserIds = authorizedFinanceUserIds?.ToHashSet() ?? [];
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
            new("Projects", "Dự án", "D"),
            new("Staff", "Nhân sự", "N"),
            new("Recruitment", "Tuyển dụng", "U"),
            new("Nominations", "Đề cử học viên", "ĐC"),
            new("Interviews", "Phỏng vấn", "P"),
            new("Contracts", "Hợp đồng", "H"),
            new("Appointments", "Lịch hẹn", "L"),
            new("Conversations", "Hội thoại", "C"),
            new("CollaborationRequests", "Lời mời & yêu cầu", "Y"),
            new("Reports", "Báo cáo", "B")
        ];
        if (CanManageSkillAssessments)
        {
            var projectIndex = Sections.ToList().FindIndex(section => section.Key == "Projects");
            Sections.Insert(projectIndex + 1, new("SkillAssessments", "Đánh giá kỹ năng", "K"));
        }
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
    public ObservableCollection<CompanyContractPermissionOption> ContractPermissions { get; }
    public bool CanAccessFinancials =>
        _currentUserId == CompanyInformationViewModel.DemoInitialAdminUserId ||
        _authorizedFinanceUserIds.Contains(_currentUserId);
    public bool CanManageSkillAssessments =>
        IsCompanyAdministrator ||
        _staffUserContext is not null &&
        (int)_staffUserContext.PositionLevel >= (int)StaffPositionLevel.Manager &&
        GetOrCreateProjectsViewModel().Projects.Any(IsLedByCurrentStaff);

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
            "CompanyInfo" => new CompanyInformationViewModel(_currentUserId, _organizationId),
            "Projects" => new CompanyProjectsViewModel(),
            "SkillAssessments" when CanManageSkillAssessments =>
                new CompanySkillAssessmentsViewModel(GetOrCreateProjectsViewModel().Projects,
                    IsCompanyAdministrator ? "Quản trị viên doanh nghiệp" : _staffUserContext!.Name,
                    IsCompanyAdministrator
                        ? GetOrCreateProjectsViewModel().Projects.ToArray()
                        : GetOrCreateProjectsViewModel().Projects.Where(IsLedByCurrentStaff).ToArray()),
            "SkillAssessments" =>
                throw new UnauthorizedAccessException("Chỉ quản trị doanh nghiệp hoặc quản lý dự án được phân công mới có quyền đánh giá kỹ năng."),
            "Staff" => new CompanyStaffViewModel(_organizationId),
            "Recruitment" => new CompanyRecruitmentViewModel(_organizationId),
            "Nominations" => new CompanyNominationsViewModel(_organizationId),
            "Interviews" => new CompanyInterviewsViewModel(),
            "Contracts" => new CompanyContractsViewModel(
                IsInitialCompanyRegistrant || _staffUserContext is null ? _currentUserId : Guid.Empty,
                _authorizedContractCreatorUserIds,
                ContractPermissions),
            "Appointments" => new CompanyAppointmentsViewModel(),
            "Conversations" => new CompanyConversationsViewModel(),
            "CollaborationRequests" => new CompanyCollaborationRequestsViewModel(_organizationId),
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

    private bool IsLedByCurrentStaff(CompanyProject project)
    {
        if (_staffUserContext is null)
            return false;

        return project.Members.Any(member =>
            string.Equals(member.Name, _staffUserContext.Name, StringComparison.OrdinalIgnoreCase) &&
            member.IsProjectLead);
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
