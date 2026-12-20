using System.Collections.ObjectModel;
using System.Globalization;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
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
    private readonly Guid? _companyId = CompanyApiContext.CompanyId;
    private string _dataNotice = "Đang tải dữ liệu từ API...";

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
        Entries = [];
        EntryTypes = ["Doanh thu", "Chi"];
        AddEntryCommand = new AsyncRelayCommand(AddEntryAsync);
        OpenCreateDialogCommand = new RelayCommand(_ => OpenCreateDialog());
        CloseCreateDialogCommand = new RelayCommand(_ => IsCreateDialogOpen = false);
        _ = LoadAsync();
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
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }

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

    public AsyncRelayCommand AddEntryCommand { get; }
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

    private async Task LoadAsync()
    {
        if (_companyId is not { } companyId)
        {
            DataNotice = "Không tìm thấy mã công ty trong phiên đăng nhập.";
            return;
        }

        try
        {
            var from = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1);
            var to = DateOnly.FromDateTime(DateTime.Today);
            var result = await CompanyApiContext.GetRequiredAsync<FinancialReportResponse>(
                $"companies/{companyId:D}/financials?from={from:yyyy-MM-dd}&to={to:yyyy-MM-dd}");
            Entries.Clear();
            foreach (var row in result.Rows)
                Entries.Add(ToEntry(row));
            NotifyTotalsChanged();
            DataNotice = "DỮ LIỆU TỪ API";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            DataNotice = exception.Message;
        }
    }

    private async Task AddEntryAsync()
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

        if (_companyId is not { } companyId)
        {
            DialogMessage = "Không tìm thấy mã công ty trong phiên đăng nhập.";
            return;
        }

        try
        {
            var occurredAt = DateTime.ParseExact(
                EntryDate, "dd/MM/yyyy", CultureInfo.GetCultureInfo("vi-VN"),
                DateTimeStyles.None);
            var row = await CompanyApiContext.PostRequiredAsync<FinancialReportRow>(
                $"companies/{companyId:D}/financials",
                new
                {
                    EntryType = EntryType == "Doanh thu" ? 0 : 1,
                    Category = EntryCategory.Trim(),
                    Description = EntryDescription.Trim(),
                    Amount = amount,
                    Currency = "VND",
                    OccurredAtUtc = new DateTimeOffset(occurredAt, TimeZoneInfo.Local.GetUtcOffset(occurredAt))
                });
            var entry = ToEntry(row);
            Entries.Insert(0, entry);
            NotifyTotalsChanged();
            StatusMessage = $"Đã thêm khoản {entry.Type.ToLowerInvariant()} “{entry.Description}”.";
            DataNotice = "DỮ LIỆU TỪ API";
            IsCreateDialogOpen = false;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            DialogMessage = exception.Message;
        }
    }

    private static CompanyFinancialEntry ToEntry(FinancialReportRow row) =>
        new(Guid.NewGuid(), row.Amount < 0 ? "Chi" : "Doanh thu", row.Category, row.Label,
            Math.Abs(row.Amount), row.Date.ToString("dd/MM/yyyy", CultureInfo.GetCultureInfo("vi-VN")));

    private void NotifyTotalsChanged()
    {
        OnPropertyChanged(nameof(TotalIncome));
        OnPropertyChanged(nameof(TotalExpenses));
        OnPropertyChanged(nameof(NetBalance));
        OnPropertyChanged(nameof(TotalIncomeLabel));
        OnPropertyChanged(nameof(TotalExpensesLabel));
        OnPropertyChanged(nameof(NetBalanceLabel));
    }

    private sealed record FinancialReportResponse(string Title, DateOnly From, DateOnly To, decimal? Total, IReadOnlyList<FinancialReportRow> Rows);
    private sealed record FinancialReportRow(string Label, string Category, decimal Amount, DateOnly Date);

    private static string FormatAmount(decimal amount) =>
        $"{amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))} VNĐ";
}
