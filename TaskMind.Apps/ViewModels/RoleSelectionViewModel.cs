using System.IO;
using System.Collections.ObjectModel;
using System.Net.Http;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels;

public sealed class RoleSelectionViewModel : ViewModelBase
{
    private static readonly IReadOnlyDictionary<string, RoleOption> AvailableRoleOptions =
        new Dictionary<string, RoleOption>(StringComparer.Ordinal)
        {
            ["Admin"] = new("Admin", "Quản trị hệ thống", "Quản lý và cấu hình toàn bộ hệ thống.", "A"),
            ["AdminCompany"] = new("AdminCompany", "Quản trị doanh nghiệp", "Quản lý tổ chức và hoạt động doanh nghiệp.", "D"),
            ["AdminSchool"] = new("AdminSchool", "Quản trị trường học", "Quản lý trường học và cộng đồng học tập.", "T"),
            ["Staff"] = new("Staff", "Nhân viên", "Tham gia công việc và hoạt động của tổ chức.", "N"),
            ["Teacher"] = new("Teacher", "Giáo viên", "Tạo nội dung và đồng hành cùng người học.", "G"),
            ["Student"] = new("Student", "Học viên", "Học tập, rèn luyện kỹ năng và theo dõi tiến độ.", "H"),
            ["User"] = new("User", "Người dùng", "Khám phá các tính năng cá nhân của TaskMind.", "U")
        };
    private readonly Func<string, Task<TaskMindApiClient.LoginResultResponse>> _selectRole;
    private readonly bool _rememberMe;
    private RoleOption? _selectedRole;
    private string _statusMessage = string.Empty;

    public RoleSelectionViewModel(
        IEnumerable<string> availableRoles,
        Func<string, Task<TaskMindApiClient.LoginResultResponse>> selectRole,
        bool rememberMe)
    {
        ArgumentNullException.ThrowIfNull(availableRoles);
        _selectRole = selectRole ?? throw new ArgumentNullException(nameof(selectRole));
        _rememberMe = rememberMe;
        Roles = new ObservableCollection<RoleOption>(availableRoles
            .Distinct(StringComparer.Ordinal)
            .Select(role => AvailableRoleOptions.TryGetValue(role, out var option)
                ? option
                : throw new InvalidOperationException($"API trả về vai trò không được hỗ trợ: {role}")));

        ContinueCommand = new AsyncRelayCommand(ContinueAsync);
    }

    public ObservableCollection<RoleOption> Roles { get; }

    public RoleOption? SelectedRole
    {
        get => _selectedRole;
        set
        {
            if (SetProperty(ref _selectedRole, value))
                StatusMessage = string.Empty;
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public event Action<TaskMindApiClient.LoginResultResponse, bool>? AuthenticationSelected;

    public AsyncRelayCommand ContinueCommand { get; }

    private async Task ContinueAsync()
    {
        if (SelectedRole is null)
        {
            StatusMessage = "Vui lòng chọn một vai trò để tiếp tục.";
            return;
        }

        try
        {
            var authentication = await _selectRole(SelectedRole.Value);
            TaskMindApiClient.Shared.SetSession(authentication, _rememberMe);
            AuthenticationSelected?.Invoke(authentication, _rememberMe);
        }
        catch (Exception exception) when (
            exception is TaskMindApiException or HttpRequestException or TaskCanceledException or
                InvalidOperationException or IOException or System.Security.Cryptography.CryptographicException)
        {
            StatusMessage = $"Không thể chọn vai trò: {exception.Message}";
        }
    }
}
