using System.Collections.ObjectModel;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels;

public sealed class RoleSelectionViewModel : ViewModelBase
{
    private RoleOption? _selectedScope;
    private string _headerTitle = "Chọn phạm vi";
    private string _headerDescription = "Chọn khu vực bạn muốn truy cập.";
    private readonly IReadOnlyCollection<string>? _availableRoles;
    private readonly string? _selectionToken;
    private readonly AuthServices _authServices = new();

    public RoleSelectionViewModel(IEnumerable<string>? availableRoles = null, string? selectionToken = null)
    {
        _availableRoles = availableRoles?.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        _selectionToken = selectionToken;
        Scopes = _availableRoles is null
            ?
            [
                new("System", "Hệ thống", "Quản trị và cấu hình nền tảng TaskMind.", "HT"),
                new("Company", "Công ty", "Quản lý doanh nghiệp, nhân sự và dự án.", "CT"),
                new("School", "Trường học", "Quản lý hoạt động giảng dạy và học tập.", "TH"),
                new("Personal", "Cá nhân", "Truy cập không gian và hoạt động cá nhân.", "CN")
            ]
            : BuildScopes(_availableRoles);

        SelectScopeCommand = new RelayCommand(SelectScope);
        SelectRoleCommand = new RelayCommand(SelectRole);
        BackToScopesCommand = new RelayCommand(_ => BackToScopes());
    }

    public ObservableCollection<RoleOption> Scopes { get; }
    public ObservableCollection<RoleOption> AvailableRoles { get; } = [];
    public bool IsSelectingScope => SelectedScope is null;
    public bool IsSelectingRole => SelectedScope is not null;
    public string HeaderTitle
    {
        get => _headerTitle;
        private set => SetProperty(ref _headerTitle, value);
    }
    public string HeaderDescription
    {
        get => _headerDescription;
        private set => SetProperty(ref _headerDescription, value);
    }
    public RoleOption? SelectedScope
    {
        get => _selectedScope;
        private set
        {
            if (!SetProperty(ref _selectedScope, value))
                return;
            OnPropertyChanged(nameof(IsSelectingScope));
            OnPropertyChanged(nameof(IsSelectingRole));
        }
    }

    public RelayCommand SelectScopeCommand { get; }
    public RelayCommand SelectRoleCommand { get; }
    public RelayCommand BackToScopesCommand { get; }
    public event Action<RoleOption, AuthServices.LoginResultResponse?>? RoleSelected;

    private static ObservableCollection<RoleOption> BuildScopes(IReadOnlyCollection<string> roles)
    {
        var scopes = new ObservableCollection<RoleOption>();
        if (roles.Contains("Admin", StringComparer.OrdinalIgnoreCase))
            scopes.Add(new("System", "Hệ thống", "Quản trị và cấu hình nền tảng TaskMind.", "HT"));
        if (roles.Any(role => role is "AdminCompany" or "Staff" or "StaffPM" or "StaffHR" or "StaffManager" or "Trainer"))
            scopes.Add(new("Company", "Công ty", "Quản lý doanh nghiệp, nhân sự và dự án.", "CT"));
        if (roles.Any(role => role is "AdminSchool" or "Teacher" or "Student"))
            scopes.Add(new("School", "Trường học", "Quản lý hoạt động giảng dạy và học tập.", "TH"));
        if (roles.Contains("User", StringComparer.OrdinalIgnoreCase))
            scopes.Add(new("Personal", "Cá nhân", "Truy cập không gian và hoạt động cá nhân.", "CN"));
        return scopes;
    }

    private bool IsRoleAvailable(string role) =>
        _availableRoles is null || _availableRoles.Contains(role, StringComparer.OrdinalIgnoreCase);

    private void SelectScope(object? parameter)
    {
        if (parameter is not RoleOption scope || !Scopes.Contains(scope))
            throw new ArgumentException("Phạm vi truy cập không hợp lệ.", nameof(parameter));

        switch (scope.Value)
        {
            case "System":
                if (IsRoleAvailable("Admin"))
                    NavigateToRole(new("Admin", "Quản trị hệ thống", "Quản lý và cấu hình nền tảng TaskMind.", "HT"));
                return;
            case "Personal":
                if (IsRoleAvailable("User"))
                    NavigateToRole(new("User", "Cá nhân", "Truy cập không gian và hoạt động cá nhân.", "CN"));
                return;
            case "Company":
                ShowRoles(scope,
                [
                    new("AdminCompany", "Quản trị", "Quản lý và phê duyệt hoạt động doanh nghiệp.", "QT"),
                    new("StaffPM", "PM · Kỹ thuật", "Quản lý dự án kỹ thuật và đánh giá kỹ năng đội dự án.", "PM"),
                    new("StaffHR", "HR · Nhân sự", "Quản lý đội ngũ, tuyển dụng và phỏng vấn.", "HR"),
                    new("Trainer", "Đào tạo", "Đề xuất chương trình mới và giao cho nhân sự cần đào tạo.", "ĐT"),
                    new("Staff", "Nhân viên", "Tham gia dự án và theo dõi chương trình được giao.", "NV")
                ]);
                return;
            case "School":
                ShowRoles(scope,
                [
                    new("AdminSchool", "Quản trị", "Quản lý tổ chức và hoạt động của trường.", "QT"),
                    new("Teacher", "Giảng viên", "Tổ chức giảng dạy và đồng hành cùng học viên.", "GV"),
                    new("Student", "Học viên", "Tham gia lớp học và theo dõi tiến độ học tập.", "HV")
                ]);
                return;
            default:
                throw new ArgumentOutOfRangeException(nameof(scope), scope.Value, "Phạm vi truy cập không được hỗ trợ.");
        }
    }

    private void ShowRoles(RoleOption scope, IEnumerable<RoleOption> roles)
    {
        SelectedScope = scope;
        AvailableRoles.Clear();
        foreach (var role in roles.Where(role => IsRoleAvailable(role.Value)))
            AvailableRoles.Add(role);
        HeaderTitle = $"Chọn vai trò · {scope.Title}";
        HeaderDescription = $"Chọn vai trò bạn muốn sử dụng trong phạm vi {scope.Title.ToLowerInvariant()}.";
    }

    private void SelectRole(object? parameter)
    {
        if (parameter is not RoleOption role || !AvailableRoles.Contains(role))
            throw new ArgumentException("Vai trò không hợp lệ trong phạm vi đã chọn.", nameof(parameter));

        _ = NavigateToRoleAsync(role);
    }

    private void BackToScopes()
    {
        SelectedScope = null;
        AvailableRoles.Clear();
        HeaderTitle = "Chọn phạm vi";
        HeaderDescription = "Chọn khu vực bạn muốn truy cập.";
    }

    private async Task NavigateToRoleAsync(RoleOption role)
    {
        AuthServices.LoginResultResponse? authentication = null;
        if (!string.IsNullOrWhiteSpace(_selectionToken))
        {
            authentication = await _authServices.SelectRoleAsync(role.Value, _selectionToken);
            _authServices.SetBearerToken(authentication.AccessToken);
        }
        RoleSelected?.Invoke(role, authentication);
    }

    private void NavigateToRole(RoleOption role) =>
        _ = NavigateToRoleAsync(role);
}
