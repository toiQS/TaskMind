using System.Collections.ObjectModel;
using TaskMind.Apps.Models;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels.Companies;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffDashboardViewModel : RoleDashboardViewModel
{
    private readonly Dictionary<string, ViewModelBase> _sectionCache = new(StringComparer.Ordinal);
    private readonly StaffUserContext _currentUser;
    private readonly StaffDepartmentRole _departmentRole;
    private StaffSectionMenuItem _selectedSection;
    private ViewModelBase _currentSection;
    private CompanyProjectsViewModel? _companyProjectsViewModel;
    private CompanyProject[] _skillAssessmentProjects = [];

    public StaffDashboardViewModel(
        StaffPositionLevel positionLevel = StaffPositionLevel.Staff,
        bool isTrainingAssignee = false,
        StaffDepartmentRole? departmentRole = null,
        bool? canManageRecruitment = null) : base(
        GetDashboardRoleName(positionLevel, isTrainingAssignee, departmentRole),
        "Theo dõi dự án, cơ hội nghề nghiệp, hội thoại và hồ sơ cá nhân.",
        Array.Empty<string>(),
        Array.Empty<DashboardMetric>(),
        Array.Empty<DashboardActivity>(),
        Array.Empty<DashboardShortcut>())
    {
        if (!Enum.IsDefined(positionLevel))
            throw new ArgumentOutOfRangeException(nameof(positionLevel), positionLevel, "Cấp bậc nhân sự không được hỗ trợ.");
        _departmentRole = ResolveDepartmentRole(positionLevel, isTrainingAssignee, departmentRole);
        if (!Enum.IsDefined(_departmentRole))
            throw new ArgumentOutOfRangeException(nameof(departmentRole), departmentRole, "Bộ phận nhân sự không được hỗ trợ.");
        if (_departmentRole is StaffDepartmentRole.ProjectManagement or StaffDepartmentRole.HumanResources &&
            (int)positionLevel < (int)StaffPositionLevel.Manager)
            throw new ArgumentException("Vai trò PM hoặc HR yêu cầu cấp quản lý trở lên.", nameof(positionLevel));

        _currentUser = new(
            "Nguyễn Hoàng Yến",
            "yen.nguyen@example.com",
            GetPositionTitle(positionLevel, _departmentRole),
            positionLevel,
            "Công ty GreenTech")
        {
            DepartmentRole = _departmentRole,
            IsTrainingAssignee = _departmentRole == StaffDepartmentRole.Trainer,
            RecruitmentPermissionGranted = canManageRecruitment
        };
        if (_departmentRole is StaffDepartmentRole.ProjectManagement or StaffDepartmentRole.Employee)
        {
            _companyProjectsViewModel = new CompanyProjectsViewModel();
            if (_departmentRole == StaffDepartmentRole.ProjectManagement)
                _skillAssessmentProjects = _companyProjectsViewModel.Projects
                    .Where(project => project.Members.Any(member =>
                        string.Equals(member.Name, _currentUser.Name, StringComparison.OrdinalIgnoreCase) &&
                        member.IsProjectLead))
                    .ToArray();
        }
        var sections = new List<StaffSectionMenuItem>();
        if (CanManageHr)
        {
            sections.Add(new("Staff", "Nhân sự", "N"));
            sections.Add(new("JobPostings", "Tin tuyển dụng", "TD"));
            sections.Add(new("Applications", "Hồ sơ ứng tuyển", "HS"));
            sections.Add(new("Nominations", "Đề cử học viên", "ĐC"));
            sections.Add(new("Interviews", "Phỏng vấn", "PV"));
            sections.Add(new("Appointments", "Lịch hẹn", "L"));
        }
        else if (_departmentRole == StaffDepartmentRole.ProjectManagement)
        {
            sections.Add(new("CompanyProjects", "Quản lý dự án", "QL"));
            sections.Add(new("Projects", "Công việc dự án", "D"));
            if (_skillAssessmentProjects.Length > 0)
                sections.Add(new("SkillAssessments", "Đánh giá kỹ năng", "K"));
            sections.Add(new("Appointments", "Lịch hẹn", "L"));
        }
        else if (_departmentRole == StaffDepartmentRole.Trainer)
        {
            sections.Add(new("Training", "Đào tạo", "ĐT"));
        }
        else if (_departmentRole == StaffDepartmentRole.Employee)
        {
            sections.Add(new("Projects", "Dự án", "D"));
            sections.Add(new("Training", "Đào tạo", "ĐT"));
        }
        sections.Add(new("Conversations", "Hội thoại", "H"));
        sections.Add(new("Profile", "Hồ sơ", "H"));
        Sections = new ObservableCollection<StaffSectionMenuItem>(sections);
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
            "CompanyProjects" when _departmentRole == StaffDepartmentRole.ProjectManagement =>
                _companyProjectsViewModel ??= new CompanyProjectsViewModel(),
            "CompanyProjects" =>
                throw new UnauthorizedAccessException("Chỉ PM kỹ thuật mới được quản lý dự án doanh nghiệp."),
            "Projects" when CanViewProjects => new StaffProjectsViewModel(_currentUser),
            "Projects" => throw new UnauthorizedAccessException("Vai trò hiện tại không có quyền truy cập dự án."),
            "SkillAssessments" when _departmentRole == StaffDepartmentRole.ProjectManagement &&
                                    _companyProjectsViewModel is not null &&
                                    _skillAssessmentProjects.Length > 0 =>
                new CompanySkillAssessmentsViewModel(
                    _companyProjectsViewModel.Projects,
                    _currentUser.Name,
                    _skillAssessmentProjects),
            "SkillAssessments" =>
                throw new UnauthorizedAccessException("Chỉ nhân sự đứng đầu dự án mới có quyền đánh giá kỹ năng."),
            "Staff" when CanManageHr => new CompanyStaffViewModel(),
            "Staff" => throw new UnauthorizedAccessException("Chỉ nhân sự cấp Quản lý trở lên mới được quản lý hồ sơ nhân sự."),
            "JobPostings" when CanManageHr => new CompanyRecruitmentViewModel(),
            "JobPostings" => throw new UnauthorizedAccessException("Chỉ nhân sự cấp Quản lý trở lên mới được quản lý tin tuyển dụng."),
            "Applications" when CanManageHr => new StaffRecruitmentViewModel(_currentUser),
            "Applications" => throw new UnauthorizedAccessException("Chỉ nhân sự cấp Quản lý trở lên mới được xử lý hồ sơ ứng tuyển."),
            "Nominations" when CanManageHr =>
                new CompanyNominationsViewModel(CompanyNominationsViewModel.DemoCompanyName),
            "Nominations" => throw new UnauthorizedAccessException("Chỉ nhân sự cấp Quản lý trở lên mới được xử lý đề cử học viên."),
            "Interviews" when CanManageHr => new CompanyInterviewsViewModel(),
            "Interviews" => throw new UnauthorizedAccessException("Chỉ nhân sự cấp Quản lý trở lên mới được quản lý phỏng vấn."),
            "Appointments" when _departmentRole is StaffDepartmentRole.ProjectManagement or StaffDepartmentRole.HumanResources =>
                new CompanyAppointmentsViewModel(_departmentRole),
            "Appointments" => throw new UnauthorizedAccessException("Vai trò hiện tại không có quyền truy cập lịch hẹn."),
            "Training" when CanCreateTraining || CanAssignTraining =>
                new CompanyTrainingViewModel(
                    GetOrCreateCompanyProjects().Projects,
                    _currentUser.Name,
                    CanCreateTraining,
                    canReview: false,
                    canAssign: CanAssignTraining),
            "Training" when _departmentRole == StaffDepartmentRole.Employee =>
                new StaffMyTrainingViewModel(_currentUser.Name),
            "Training" => throw new UnauthorizedAccessException("Vai trò hiện tại không có quyền truy cập chương trình đào tạo."),
            "Conversations" => new StaffConversationsViewModel(),
            "Profile" => new StaffProfileViewModel(_currentUser),
            _ => throw new ArgumentOutOfRangeException(nameof(key), key, "Danh mục nhân viên không được hỗ trợ.")
        };

        _sectionCache.Add(key, section);
        return section;
    }

    private bool CanCreateTraining => _departmentRole == StaffDepartmentRole.Trainer;
    private bool CanManageHr => _currentUser.CanManageRecruitment;
    private bool CanAssignTraining =>
        CanCreateTraining && _currentUser.IsTrainingAssignee;
    private bool CanViewProjects =>
        _departmentRole is StaffDepartmentRole.ProjectManagement or StaffDepartmentRole.Employee;

    private CompanyProjectsViewModel GetOrCreateCompanyProjects()
    {
        _companyProjectsViewModel ??= new CompanyProjectsViewModel();
        return _companyProjectsViewModel;
    }

    private static StaffDepartmentRole ResolveDepartmentRole(
        StaffPositionLevel positionLevel,
        bool isTrainingAssignee,
        StaffDepartmentRole? departmentRole) =>
        departmentRole ?? (isTrainingAssignee
            ? StaffDepartmentRole.Trainer
            : (int)positionLevel >= (int)StaffPositionLevel.Manager
                ? StaffDepartmentRole.HumanResources
                : StaffDepartmentRole.Employee);

    private static string GetDashboardRoleName(
        StaffPositionLevel positionLevel,
        bool isTrainingAssignee,
        StaffDepartmentRole? departmentRole) =>
        ResolveDepartmentRole(positionLevel, isTrainingAssignee, departmentRole) switch
        {
            StaffDepartmentRole.ProjectManagement => "PM · Bộ phận kỹ thuật",
            StaffDepartmentRole.HumanResources => "HR · Bộ phận nhân sự",
            StaffDepartmentRole.Trainer => "Đào tạo",
            StaffDepartmentRole.Employee => "Nhân viên",
            _ => throw new ArgumentOutOfRangeException(nameof(departmentRole), departmentRole, "Bộ phận nhân sự không được hỗ trợ.")
        };

    private static string GetPositionTitle(
        StaffPositionLevel positionLevel,
        StaffDepartmentRole departmentRole) => departmentRole switch
    {
        StaffDepartmentRole.ProjectManagement => "PM cấp cao · Bộ phận kỹ thuật",
        StaffDepartmentRole.HumanResources => "HR cấp cao · Bộ phận nhân sự",
        StaffDepartmentRole.Trainer => "Người đào tạo",
        StaffDepartmentRole.Employee => GetEmployeePositionTitle(positionLevel),
        _ => throw new ArgumentOutOfRangeException(nameof(departmentRole), departmentRole, "Bộ phận nhân sự không được hỗ trợ.")
    };

    private static string GetEmployeePositionTitle(StaffPositionLevel positionLevel) => positionLevel switch
    {
        StaffPositionLevel.Staff => "Nhân viên",
        StaffPositionLevel.TeamLead => "Trưởng nhóm",
        StaffPositionLevel.Manager => "Quản lý dự án",
        StaffPositionLevel.Director => "Giám đốc",
        StaffPositionLevel.Executive => "Ban điều hành",
        _ => throw new ArgumentOutOfRangeException(nameof(positionLevel), positionLevel, "Cấp bậc nhân sự không được hỗ trợ.")
    };
}
