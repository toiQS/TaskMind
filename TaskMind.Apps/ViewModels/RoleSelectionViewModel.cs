using System.Collections.ObjectModel;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels;

public sealed record RoleOption(
    string Value,
    string Title,
    string Description,
    string Symbol);

public sealed class RoleSelectionViewModel : ViewModelBase
{
    private RoleOption? _selectedRole;
    private string _statusMessage = string.Empty;

    public RoleSelectionViewModel()
    {
        Roles = new ObservableCollection<RoleOption>
        {
            new("Admin", "Quản trị hệ thống", "Quản lý và cấu hình toàn bộ hệ thống.", "A"),
            new("AdminCompany", "Quản trị doanh nghiệp", "Quản lý tổ chức và hoạt động doanh nghiệp.", "D"),
            new("AdminSchool", "Quản trị trường học", "Quản lý trường học và cộng đồng học tập.", "T"),
            new("Staff", "Nhân viên", "Tham gia công việc và hoạt động của tổ chức.", "N"),
            new("Teacher", "Giáo viên", "Tạo nội dung và đồng hành cùng người học.", "G"),
            new("Student", "Học viên", "Học tập, rèn luyện kỹ năng và theo dõi tiến độ.", "H"),
            new("User", "Người dùng", "Khám phá các tính năng cá nhân của TaskMind.", "U")
        };

        ContinueCommand = new RelayCommand(_ => Continue());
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

    public event Action<RoleOption>? RoleSelected;

    public RelayCommand ContinueCommand { get; }

    private void Continue()
    {
        if (SelectedRole is null)
        {
            StatusMessage = "Vui lòng chọn một vai trò để tiếp tục.";
            return;
        }

        RoleSelected?.Invoke(SelectedRole);
    }
}
