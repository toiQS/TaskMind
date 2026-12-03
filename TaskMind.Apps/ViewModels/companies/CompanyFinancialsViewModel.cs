using System.Collections.ObjectModel;
using System.Globalization;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyFinancialsViewModel : ViewModelBase
{
    private readonly bool _isInitialAdmin;
    private string _entryType = "Doanh thu";
    private string _entryCategory = string.Empty;
    private string _entryDescription = string.Empty;
    private string _entryAmount = string.Empty;
    private string _entryDate = DateTime.Now.ToString("dd/MM/yyyy");
    private string _dialogMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isCreateDialogOpen;

    public CompanyFinancialsViewModel(
        Guid currentUserId,
        bool canAccessFinancials,
        ObservableCollection<CompanyFinancePermissionOption> financePermissions)
    {
        ArgumentNullException.ThrowIfNull(financePermissions);
        _isInitialAdmin = currentUserId == CompanyInformationViewModel.DemoInitialAdminUserId;
        if (!_isInitialAdmin && !canAccessFinancials)
            throw new UnauthorizedAccessException("Bạn chưa được cấp quyền xem doanh thu và chi.");

        FinancePermissions = financePermissions;
        Entries =
        [
            new("FIN-001", "Doanh thu", "Hợp đồng", "Thanh toán giai đoạn 1 · GreenTech", 45_000_000m, "01/12/2026"),
            new("FIN-002", "Chi", "Nhân sự", "Chi phí nhân sự tháng 12", 28_000_000m, "02/12/2026"),
            new("FIN-003", "Doanh thu", "Dịch vụ", "Phí triển khai nền tảng học tập", 32_500_000m, "02/12/2026"),
            new("FIN-004", "Chi", "Vận hành", "Chi phí máy chủ và dịch vụ đám mây", 6_800_000m, "03/12/2026")
        ];
        EntryTypes = ["Doanh thu", "Chi"];
        AddEntryCommand = new RelayCommand(_ => AddEntry());
        OpenCreateDialogCommand = new RelayCommand(_ => OpenCreateDialog());
        CloseCreateDialogCommand = new RelayCommand(_ => IsCreateDialogOpen = false);
    }

    public ObservableCollection<CompanyFinancialEntry> Entries { get; }
    public ObservableCollection<string> EntryTypes { get; }
    public ObservableCollection<CompanyFinancePermissionOption> FinancePermissions { get; }
    public decimal TotalIncome => Entries.Where(entry => entry.Type == "Doanh thu").Sum(entry => entry.Amount);
    public decimal TotalExpenses => Entries.Where(entry => entry.Type == "Chi").Sum(entry => entry.Amount);
    public decimal NetBalance => TotalIncome - TotalExpenses;
    public string TotalIncomeLabel => FormatAmount(TotalIncome);
    public string TotalExpensesLabel => FormatAmount(TotalExpenses);
    public string NetBalanceLabel => FormatAmount(NetBalance);
    public bool IsInitialAdmin => _isInitialAdmin;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool IsAnyDialogOpen => IsCreateDialogOpen;
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";

    public string EntryType
    {
        get => _entryType;
        set => SetProperty(ref _entryType, value);
    }

    public string EntryCategory
    {
        get => _entryCategory;
        set => SetProperty(ref _entryCategory, value);
    }

    public string EntryDescription
    {
        get => _entryDescription;
        set => SetProperty(ref _entryDescription, value);
    }

    public string EntryAmount
    {
        get => _entryAmount;
        set => SetProperty(ref _entryAmount, value);
    }

    public string EntryDate
    {
        get => _entryDate;
        set => SetProperty(ref _entryDate, value);
    }

    public string DialogMessage
    {
        get => _dialogMessage;
        private set => SetProperty(ref _dialogMessage, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    public bool IsCreateDialogOpen
    {
        get => _isCreateDialogOpen;
        private set
        {
            if (SetProperty(ref _isCreateDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public RelayCommand AddEntryCommand { get; }
    public RelayCommand OpenCreateDialogCommand { get; }
    public RelayCommand CloseCreateDialogCommand { get; }

    private void OpenCreateDialog()
    {
        EntryType = EntryTypes[0];
        EntryCategory = string.Empty;
        EntryDescription = string.Empty;
        EntryAmount = string.Empty;
        EntryDate = DateTime.Now.ToString("dd/MM/yyyy");
        DialogMessage = string.Empty;
        IsCreateDialogOpen = true;
    }

    private void AddEntry()
    {
        if (!EntryTypes.Contains(EntryType))
        {
            DialogMessage = "Vui lòng chọn loại giao dịch hợp lệ.";
            return;
        }

        if (string.IsNullOrWhiteSpace(EntryCategory) ||
            string.IsNullOrWhiteSpace(EntryDescription) ||
            string.IsNullOrWhiteSpace(EntryDate))
        {
            DialogMessage = "Vui lòng nhập danh mục, nội dung và ngày ghi nhận.";
            return;
        }

        if (!decimal.TryParse(EntryAmount, NumberStyles.Number, CultureInfo.CurrentCulture, out var amount) ||
            amount <= 0)
        {
            DialogMessage = "Số tiền phải lớn hơn 0 và đúng định dạng.";
            return;
        }

        if (!DateTime.TryParseExact(EntryDate, "dd/MM/yyyy", CultureInfo.GetCultureInfo("vi-VN"),
                DateTimeStyles.None, out _))
        {
            DialogMessage = "Ngày ghi nhận không hợp lệ (định dạng dd/MM/yyyy).";
            return;
        }

        var entry = new CompanyFinancialEntry(
            $"FIN-{Entries.Count + 1:000}",
            EntryType,
            EntryCategory.Trim(),
            EntryDescription.Trim(),
            amount,
            EntryDate);
        Entries.Insert(0, entry);
        OnPropertyChanged(nameof(TotalIncome));
        OnPropertyChanged(nameof(TotalExpenses));
        OnPropertyChanged(nameof(NetBalance));
        OnPropertyChanged(nameof(TotalIncomeLabel));
        OnPropertyChanged(nameof(TotalExpensesLabel));
        OnPropertyChanged(nameof(NetBalanceLabel));
        StatusMessage = $"Đã thêm khoản {entry.Type.ToLowerInvariant()} “{entry.Description}” trong bản xem trước.";
        IsCreateDialogOpen = false;
    }

    private static string FormatAmount(decimal amount) =>
        $"{amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))} VNĐ";
}

public sealed class CompanyFinancePermissionOption : ViewModelBase
{
    private readonly Action<Guid, bool> _updatePermission;
    private readonly bool _canBeManaged;
    private bool _hasAccess;

    public CompanyFinancePermissionOption(
        Guid userId,
        string name,
        string role,
        bool hasAccess,
        bool canBeManaged,
        Action<Guid, bool> updatePermission)
    {
        UserId = userId;
        Name = name;
        Role = role;
        _hasAccess = hasAccess;
        _canBeManaged = canBeManaged;
        _updatePermission = updatePermission ?? throw new ArgumentNullException(nameof(updatePermission));
    }

    public Guid UserId { get; }
    public string Name { get; }
    public string Role { get; }
    public bool CanBeManaged => _canBeManaged;

    public bool HasAccess
    {
        get => _hasAccess;
        set
        {
            if (_hasAccess == value)
                return;
            if (!CanBeManaged)
                throw new UnauthorizedAccessException("Chỉ quản trị viên khởi tạo ban đầu mới được cấp quyền tài chính.");

            _updatePermission(UserId, value);
            SetProperty(ref _hasAccess, value);
        }
    }
}
