using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.Text;
using TaskMind.Apps.Models.Admins;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminAccountListViewModel : ViewModelBase
{
    private readonly AdminAccountWorkspace _workspace;
    private string _searchText = string.Empty;
    private AccountRoleFilter _selectedRoleFilter;
    private AccountStatusFilter _selectedStatusFilter;
    private AccountStatusChoice _selectedStatusChoice;
    private AdminAccountRecord? _selectedAccount;
    private string _newAdminEmail = string.Empty;
    private string _newAdminPassword = string.Empty;
    private string _newAdminCitizenId = string.Empty;
    private string _createAdminMessage = string.Empty;
    private string _statusChangeReason = string.Empty;
    private string _statusChangeMessage = string.Empty;
    private bool _isCreateDialogOpen;
    private bool _isDetailsDialogOpen;
    private bool _isStatusDialogOpen;
    private string _dataNotice = "Đang tải tài khoản từ máy chủ…";

    public AdminAccountListViewModel(AdminAccountWorkspace workspace)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        Accounts.Clear();
        _selectedRoleFilter = RoleFilters[0];
        _selectedStatusFilter = StatusFilters[0];
        _selectedStatusChoice = StatusChoices[1];
        _workspace.Accounts.CollectionChanged += (_, _) => RefreshAccounts();

        OpenCreateAdminCommand = new RelayCommand(_ => OpenCreateAdminDialog());
        CloseCreateAdminCommand = new RelayCommand(_ => CloseCreateAdminDialog());
        CreateAdminCommand = new RelayCommand(_ => CreateAdminPreview());
        ShowDetailsCommand = new RelayCommand(ShowDetails);
        CloseDetailsCommand = new RelayCommand(_ => IsDetailsDialogOpen = false);
        BeginStatusChangeCommand = new RelayCommand(
            BeginStatusChange,
            parameter => parameter is AdminAccountRecord { CanChangeStatus: true });
        CloseStatusDialogCommand = new RelayCommand(_ => IsStatusDialogOpen = false);
        ApplyStatusChangeCommand = new RelayCommand(_ => ApplyStatusChange());
        _ = LoadAccountsAsync();
    }

    public ObservableCollection<AdminAccountRecord> Accounts => _workspace.Accounts;

    public ObservableCollection<AccountRoleFilter> RoleFilters { get; } =
    [
        new(null, "Mọi vai trò"),
        new(AdminAccountRole.Admin, "Admin"),
        new(AdminAccountRole.AdminCompany, "Admin công ty"),
        new(AdminAccountRole.AdminSchool, "Admin trường"),
        new(AdminAccountRole.Staff, "Staff"),
        new(AdminAccountRole.Teacher, "Teacher"),
        new(AdminAccountRole.Student, "Student"),
        new(AdminAccountRole.User, "User")
    ];

    public ObservableCollection<AccountStatusFilter> StatusFilters { get; } =
    [
        new(null, "Mọi trạng thái"),
        new(AdminAccountStatus.Active, "Active"),
        new(AdminAccountStatus.Paused, "Paused"),
        new(AdminAccountStatus.Blocked, "Blocked"),
        new(AdminAccountStatus.Deleted, "Deleted")
    ];

    public ObservableCollection<AccountStatusChoice> StatusChoices { get; } =
    [
        new(AdminAccountStatus.Active, "Kích hoạt (Active)"),
        new(AdminAccountStatus.Paused, "Tạm khóa (Paused)"),
        new(AdminAccountStatus.Blocked, "Cấm (Blocked)")
    ];

    public IEnumerable<AdminAccountRecord> FilteredAccounts
    {
        get
        {
            var search = SearchText.Trim();
            return Accounts
                .Where(account => SelectedRoleFilter.Role is null ||
                                  account.Role == SelectedRoleFilter.Role)
                .Where(account => SelectedStatusFilter.Status is null ||
                                  account.Status == SelectedStatusFilter.Status)
                .Where(account => search.Length == 0 ||
                                  account.Id.ToString().Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                  account.DisplayName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                  account.Email.Contains(search, StringComparison.OrdinalIgnoreCase))
                .ToArray();
        }
    }

    public int AccountCount => Accounts.Count;
    public int ActiveCount => Accounts.Count(account => account.Status == AdminAccountStatus.Active);
    public int PausedCount => Accounts.Count(account => account.Status == AdminAccountStatus.Paused);
    public int BlockedCount => Accounts.Count(account => account.Status == AdminAccountStatus.Blocked);
    public int DeletedCount => Accounts.Count(account => account.Status == AdminAccountStatus.Deleted);
    public bool HasNoFilteredAccounts => !FilteredAccounts.Any();

    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                OnPropertyChanged(nameof(FilteredAccounts));
                OnPropertyChanged(nameof(HasNoFilteredAccounts));
            }
        }
    }

    public AccountRoleFilter SelectedRoleFilter
    {
        get => _selectedRoleFilter;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (SetProperty(ref _selectedRoleFilter, value))
            {
                OnPropertyChanged(nameof(FilteredAccounts));
                OnPropertyChanged(nameof(HasNoFilteredAccounts));
            }
        }
    }

    public AccountStatusFilter SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (SetProperty(ref _selectedStatusFilter, value))
            {
                OnPropertyChanged(nameof(FilteredAccounts));
                OnPropertyChanged(nameof(HasNoFilteredAccounts));
            }
        }
    }

    public AccountStatusChoice SelectedStatusChoice
    {
        get => _selectedStatusChoice;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetProperty(ref _selectedStatusChoice, value);
        }
    }

    public AdminAccountRecord? SelectedAccount
    {
        get => _selectedAccount;
        private set => SetProperty(ref _selectedAccount, value);
    }

    public string NewAdminEmail
    {
        get => _newAdminEmail;
        set => SetProperty(ref _newAdminEmail, value);
    }

    public string NewAdminPassword
    {
        get => _newAdminPassword;
        set => SetProperty(ref _newAdminPassword, value);
    }

    public string NewAdminCitizenId
    {
        get => _newAdminCitizenId;
        set => SetProperty(ref _newAdminCitizenId, value);
    }

    public string CreateAdminMessage
    {
        get => _createAdminMessage;
        private set => SetProperty(ref _createAdminMessage, value);
    }

    public string StatusChangeReason
    {
        get => _statusChangeReason;
        set => SetProperty(ref _statusChangeReason, value);
    }

    public string StatusChangeMessage
    {
        get => _statusChangeMessage;
        private set => SetProperty(ref _statusChangeMessage, value);
    }

    public bool IsCreateDialogOpen
    {
        get => _isCreateDialogOpen;
        set
        {
            if (SetProperty(ref _isCreateDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public bool IsDetailsDialogOpen
    {
        get => _isDetailsDialogOpen;
        set
        {
            if (SetProperty(ref _isDetailsDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public bool IsStatusDialogOpen
    {
        get => _isStatusDialogOpen;
        set
        {
            if (SetProperty(ref _isStatusDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public bool IsAnyDialogOpen =>
        IsCreateDialogOpen || IsDetailsDialogOpen || IsStatusDialogOpen;

    public RelayCommand OpenCreateAdminCommand { get; }
    public RelayCommand CloseCreateAdminCommand { get; }
    public RelayCommand CreateAdminCommand { get; }
    public RelayCommand ShowDetailsCommand { get; }
    public RelayCommand CloseDetailsCommand { get; }
    public RelayCommand BeginStatusChangeCommand { get; }
    public RelayCommand CloseStatusDialogCommand { get; }
    public RelayCommand ApplyStatusChangeCommand { get; }

    private void RefreshAccounts()
    {
        OnPropertyChanged(nameof(FilteredAccounts));
        OnPropertyChanged(nameof(AccountCount));
        OnPropertyChanged(nameof(ActiveCount));
        OnPropertyChanged(nameof(PausedCount));
        OnPropertyChanged(nameof(BlockedCount));
        OnPropertyChanged(nameof(DeletedCount));
        OnPropertyChanged(nameof(HasNoFilteredAccounts));
    }

    private void OpenCreateAdminDialog()
    {
        CreateAdminMessage = string.Empty;
        NewAdminEmail = string.Empty;
        NewAdminPassword = string.Empty;
        NewAdminCitizenId = string.Empty;
        IsCreateDialogOpen = true;
    }

    private void CloseCreateAdminDialog()
    {
        NewAdminPassword = string.Empty;
        NewAdminCitizenId = string.Empty;
        IsCreateDialogOpen = false;
    }

    private async void CreateAdminPreview()
    {
        var email = NewAdminEmail.Trim();
        if (email.Length > 254 || !new EmailAddressAttribute().IsValid(email))
        {
            CreateAdminMessage = "Vui lòng nhập email hợp lệ.";
            return;
        }

        if (Accounts.Any(account => string.Equals(
                account.Email, email, StringComparison.OrdinalIgnoreCase)))
        {
            CreateAdminMessage = "Email đã tồn tại trong danh sách mẫu.";
            return;
        }

        if (NewAdminPassword.Length < 8 || Encoding.UTF8.GetByteCount(NewAdminPassword) > 72)
        {
            CreateAdminMessage = "Mật khẩu cần ít nhất 8 ký tự và tối đa 72 byte UTF-8.";
            return;
        }

        if (NewAdminCitizenId.Length != 12 ||
            NewAdminCitizenId.Any(character => character is < '0' or > '9'))
        {
            CreateAdminMessage = "Mã định danh phải gồm đúng 12 chữ số ASCII.";
            return;
        }

        try
        {
            var created = await AdminApiSupport.PostDataAsync<SystemAdminDto>(
                "admin/system-administrators",
                new { Email = email, Password = NewAdminPassword, CitizenId = NewAdminCitizenId });
            await LoadAccountsAsync();
            CreateAdminMessage = $"Đã tạo tài khoản quản trị {created.Email}.";
            NewAdminPassword = string.Empty;
            NewAdminCitizenId = string.Empty;
        }
        catch (Exception exception)
        {
            CreateAdminMessage = $"Không thể tạo Admin: {exception.Message}";
        }
    }

    private void ShowDetails(object? parameter)
    {
        if (parameter is not AdminAccountRecord account)
            throw new ArgumentException("Tài khoản cần xem chi tiết không hợp lệ.", nameof(parameter));

        SelectedAccount = account;
        IsDetailsDialogOpen = true;
    }

    private void BeginStatusChange(object? parameter)
    {
        if (parameter is not AdminAccountRecord account)
            throw new ArgumentException("Tài khoản cần đổi trạng thái không hợp lệ.", nameof(parameter));
        SelectedAccount = account;
        SelectedStatusChoice = account.Status == AdminAccountStatus.Active
            ? StatusChoices[1]
            : StatusChoices[0];
        StatusChangeReason = string.Empty;
        StatusChangeMessage = string.Empty;
        IsStatusDialogOpen = true;
    }

    private async void ApplyStatusChange()
    {
        var reason = StatusChangeReason.Trim();
        if (SelectedAccount is null)
            throw new InvalidOperationException("Chưa chọn tài khoản cần đổi trạng thái.");
        if (reason.Length == 0)
        {
            StatusChangeMessage = "Vui lòng nhập lý do thao tác.";
            return;
        }

        if (reason.Length > 500)
        {
            StatusChangeMessage = "Lý do không được vượt quá 500 ký tự.";
            return;
        }

        if (SelectedAccount.Status == SelectedStatusChoice.Status)
        {
            StatusChangeMessage = "Trạng thái mới đang trùng với trạng thái hiện tại.";
            return;
        }

        try
        {
            var result = await AdminApiSupport.PatchDataAsync<AdminApiSupport.AdminAccountDto>(
                $"admin/accounts/{SelectedAccount.Id}",
                new
                {
                    Status = SelectedStatusChoice.Status.ToString(),
                    Roles = new[] { SelectedAccount.Role.ToString() },
                    Reason = reason
                });
            var updatedAccount = ToAccount(result);
            _workspace.UpdateAccount(updatedAccount);
            SelectedAccount = updatedAccount;
            IsStatusDialogOpen = false;
            RefreshAccounts();
            DataNotice = "Tài khoản đã được cập nhật qua API.";
        }
        catch (Exception exception)
        {
            StatusChangeMessage = $"Không thể cập nhật tài khoản: {exception.Message}";
        }
    }

    private async Task LoadAccountsAsync()
    {
        try
        {
            var page = await AdminApiSupport.GetDataAsync<AdminApiSupport.Page<AdminApiSupport.AdminAccountDto>>(
                "admin/accounts?page=1&pageSize=100");
            Accounts.Clear();
            foreach (var account in page.Items)
                Accounts.Add(ToAccount(account));
            DataNotice = $"Đã tải {Accounts.Count} tài khoản từ API. DTO không chứa ngày tạo, xác minh, tổ chức hoặc liên kết.";
        }
        catch (Exception exception)
        {
            Accounts.Clear();
            DataNotice = $"Không thể tải tài khoản từ API: {exception.Message}";
        }
    }

    private static AdminAccountRecord ToAccount(AdminApiSupport.AdminAccountDto account) =>
        new(account.Id, account.DisplayName, account.Email,
            Enum.TryParse<AdminAccountRole>(account.Role, true, out var role) ? role : AdminAccountRole.User,
            Enum.TryParse<AdminAccountStatus>(account.Status, true, out var status) ? status : AdminAccountStatus.Active,
            false, DateTime.MinValue, null, null, null);

    private sealed record SystemAdminDto(Guid AccountId, string Email, string Role);
}
