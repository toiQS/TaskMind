using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public abstract class CompanyManagementViewModel : ViewModelBase
{
    private CompanyManagementRecord _selectedRecord;
    private CompanyManagementAction? _pendingAction;
    private string _actionReason = string.Empty;
    private string _newRecordTitle = string.Empty;
    private string _newPosition = string.Empty;
    private string _newEmploymentType = "Toàn thời gian";
    private string _newWorkingTime = string.Empty;
    private string _newRecordLocation = string.Empty;
    private string _newRecordDescription = string.Empty;
    private string _newJobRequirements = string.Empty;
    private string _newBenefits = string.Empty;
    private string _newSalaryType = "Mức cố định";
    private string _newSalaryAmount = string.Empty;
    private string _newSalaryMinimum = string.Empty;
    private string _newSalaryMaximum = string.Empty;
    private string _dialogMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isActionDialogOpen;
    private bool _isCreateDialogOpen;
    private string _dataNotice = "Chưa tải dữ liệu từ API.";

    protected CompanyManagementViewModel(
        string title,
        string description,
        IEnumerable<CompanyManagementRecord> records,
        bool canCreateNew = false)
    {
        Title = title;
        Description = description;
        Records = new ObservableCollection<CompanyManagementRecord>(records);
        _selectedRecord = Records.FirstOrDefault() ?? EmptyRecord;
        CanCreateNew = canCreateNew;
        RequestActionCommand = new RelayCommand(RequestAction);
        ConfirmActionCommand = new AsyncRelayCommand(ConfirmActionAsync);
        CreateNewCommand = new RelayCommand(_ => OpenCreateDialog());
        ConfirmCreateCommand = new AsyncRelayCommand(ConfirmCreateAsync);
        CloseDialogCommand = new RelayCommand(_ => CloseDialog());
        SaveContractCommand = new RelayCommand(_ => SaveElectronicContract());
    }

    public string Title { get; }
    public string Description { get; }
    public string DataNotice
    {
        get => _dataNotice;
        protected set => SetProperty(ref _dataNotice, value);
    }
    public ObservableCollection<CompanyManagementRecord> Records { get; }
    public bool CanCreateNew { get; }
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool HasNoAvailableActions => AvailableActions.Count == 0;
    public bool HasRecords => Records.Count > 0;
    public bool HasNoRecords => !HasRecords;
    public bool HasElectronicContract => !string.IsNullOrWhiteSpace(SelectedRecord.ElectronicContent);
    public bool IsRecruitmentLocationVisible => NewEmploymentType != "Làm việc từ xa";
    public virtual bool IsRecruitmentManagement => false;
    public virtual bool IsContractManagement => false;
    public virtual bool ShowContractPermissionManagement => false;
    public virtual string ContractAccessNotice => string.Empty;
    public virtual IReadOnlyList<CompanyContractPermissionOption> ContractPermissions =>
        Array.Empty<CompanyContractPermissionOption>();
    public string CreateDialogTitle => IsContractManagement ? "Khởi tạo hợp đồng" : "Tạo tin tuyển dụng";
    public ObservableCollection<string> EmploymentTypes { get; } =
    [
        "Toàn thời gian",
        "Bán thời gian",
        "Thực tập",
        "Làm việc từ xa"
    ];
    public ObservableCollection<string> RecruitmentSalaryTypes { get; } =
    [
        "Mức cố định",
        "Khoảng lương"
    ];
    public bool IsFixedSalary => NewSalaryType == RecruitmentSalaryTypes[0];
    public bool IsSalaryRange => NewSalaryType == RecruitmentSalaryTypes[1];
    public bool IsAnyDialogOpen => IsActionDialogOpen || IsCreateDialogOpen;
    public IReadOnlyList<CompanyManagementAction> AvailableActions => SelectedRecord.Actions;

    public CompanyManagementRecord SelectedRecord
    {
        get => _selectedRecord;
        set
        {
            value ??= EmptyRecord;
            if (!SetProperty(ref _selectedRecord, value))
                return;

            OnPropertyChanged(nameof(AvailableActions));
            OnPropertyChanged(nameof(HasNoAvailableActions));
            OnPropertyChanged(nameof(HasElectronicContract));
        }
    }

    public string ActionReason
    {
        get => _actionReason;
        set => SetProperty(ref _actionReason, value);
    }

    public string NewRecordTitle
    {
        get => _newRecordTitle;
        set => SetProperty(ref _newRecordTitle, value);
    }

    public string NewPosition
    {
        get => _newPosition;
        set => SetProperty(ref _newPosition, value);
    }

    public string NewEmploymentType
    {
        get => _newEmploymentType;
        set
        {
            if (SetProperty(ref _newEmploymentType, value))
            {
                if (!IsRecruitmentLocationVisible)
                    NewRecordLocation = string.Empty;
                OnPropertyChanged(nameof(IsRecruitmentLocationVisible));
            }
        }
    }

    public string NewWorkingTime
    {
        get => _newWorkingTime;
        set => SetProperty(ref _newWorkingTime, value);
    }

    public string NewRecordLocation
    {
        get => _newRecordLocation;
        set => SetProperty(ref _newRecordLocation, value);
    }

    public string NewRecordDescription
    {
        get => _newRecordDescription;
        set => SetProperty(ref _newRecordDescription, value);
    }

    public string NewJobRequirements
    {
        get => _newJobRequirements;
        set => SetProperty(ref _newJobRequirements, value);
    }

    public string NewBenefits
    {
        get => _newBenefits;
        set => SetProperty(ref _newBenefits, value);
    }

    public string NewSalaryType
    {
        get => _newSalaryType;
        set
        {
            if (SetProperty(ref _newSalaryType, value))
            {
                OnPropertyChanged(nameof(IsFixedSalary));
                OnPropertyChanged(nameof(IsSalaryRange));
            }
        }
    }

    public string NewSalaryAmount
    {
        get => _newSalaryAmount;
        set => SetProperty(ref _newSalaryAmount, value);
    }

    public string NewSalaryMinimum
    {
        get => _newSalaryMinimum;
        set => SetProperty(ref _newSalaryMinimum, value);
    }

    public string NewSalaryMaximum
    {
        get => _newSalaryMaximum;
        set => SetProperty(ref _newSalaryMaximum, value);
    }

    public string DialogMessage
    {
        get => _dialogMessage;
        protected set => SetProperty(ref _dialogMessage, value);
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

    public string PendingActionLabel => _pendingAction?.Label ?? string.Empty;
    public string PendingConfirmationText => _pendingAction?.ConfirmationText ?? string.Empty;
    public bool IsPendingReasonRequired => _pendingAction?.RequiresReason == true;

    public bool IsActionDialogOpen
    {
        get => _isActionDialogOpen;
        private set
        {
            if (SetProperty(ref _isActionDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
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

    public RelayCommand RequestActionCommand { get; }
    public AsyncRelayCommand ConfirmActionCommand { get; }
    public RelayCommand CreateNewCommand { get; }
    public AsyncRelayCommand ConfirmCreateCommand { get; }
    public RelayCommand CloseDialogCommand { get; }
    public RelayCommand SaveContractCommand { get; }

    protected abstract CompanyManagementRecord ApplyAction(
        CompanyManagementRecord record,
        CompanyManagementAction action,
        string reason);

    protected virtual CompanyManagementRecord CreateRecord() =>
        throw new InvalidOperationException($"{Title} không hỗ trợ tạo bản ghi mới.");

    protected virtual string? ValidateNewRecord() => null;
    protected virtual void ResetNewRecordFields()
    {
    }

    protected virtual bool TryPersistCreatedRecord(CompanyManagementRecord record) => true;
    protected virtual Task<CompanyManagementRecord> PersistCreatedRecordAsync(CompanyManagementRecord record) =>
        Task.FromResult(record);
    protected virtual Task<CompanyManagementRecord> ApplyActionAsync(
        CompanyManagementRecord record, CompanyManagementAction action, string reason) =>
        Task.FromResult(ApplyAction(record, action, reason));
    protected virtual string GetCreateSuccessMessage(CompanyManagementRecord record) =>
        $"Đã tạo “{record.Title}” trong bản xem trước.";

    private void RequestAction(object? parameter)
    {
        if (parameter is not CompanyManagementAction action)
            throw new ArgumentException("Thao tác quản trị không hợp lệ.", nameof(parameter));

        if (!AvailableActions.Any(item => item.Key == action.Key))
        {
            DialogMessage = "Thao tác này hiện không khả dụng.";
            return;
        }

        _pendingAction = action;
        ActionReason = string.Empty;
        DialogMessage = string.Empty;
        OnPropertyChanged(nameof(PendingActionLabel));
        OnPropertyChanged(nameof(PendingConfirmationText));
        OnPropertyChanged(nameof(IsPendingReasonRequired));
        IsActionDialogOpen = true;
    }

    private async Task ConfirmActionAsync()
    {
        var action = _pendingAction ??
                     throw new InvalidOperationException("Chưa chọn thao tác quản trị.");
        var reason = ActionReason.Trim();
        if (action.RequiresReason && reason.Length == 0)
        {
            DialogMessage = "Vui lòng nhập lý do thực hiện thao tác.";
            return;
        }
        if (!AvailableActions.Any(item => item.Key == action.Key))
        {
            DialogMessage = "Thao tác này hiện không khả dụng.";
            return;
        }

        try
        {
            var updatedRecord = await ApplyActionAsync(SelectedRecord, action, reason);
            ReplaceSelectedRecord(updatedRecord);
            StatusMessage = $"Đã cập nhật “{updatedRecord.Title}”.";
            CloseDialog();
        }
        catch (Exception exception)
        {
            DialogMessage = exception.Message;
        }
    }

    private void OpenCreateDialog()
    {
        if (!CanCreateNew)
            return;

        NewRecordTitle = string.Empty;
        NewPosition = string.Empty;
        NewEmploymentType = EmploymentTypes[0];
        NewWorkingTime = string.Empty;
        NewRecordLocation = string.Empty;
        NewRecordDescription = string.Empty;
        NewJobRequirements = string.Empty;
        NewBenefits = string.Empty;
        NewSalaryType = RecruitmentSalaryTypes[0];
        NewSalaryAmount = string.Empty;
        NewSalaryMinimum = string.Empty;
        NewSalaryMaximum = string.Empty;
        ResetNewRecordFields();
        DialogMessage = string.Empty;
        IsCreateDialogOpen = true;
    }

    private async Task ConfirmCreateAsync()
    {
        if (!CanCreateNew)
            return;
        if (string.IsNullOrWhiteSpace(NewRecordTitle))
        {
            DialogMessage = "Vui lòng nhập tiêu đề.";
            return;
        }
        var validationMessage = ValidateNewRecord();
        if (validationMessage is not null)
        {
            DialogMessage = validationMessage;
            return;
        }

        var record = CreateRecord();
        if (!TryPersistCreatedRecord(record))
            return;

        try
        {
            record = await PersistCreatedRecordAsync(record);
            Records.Insert(0, record);
            OnPropertyChanged(nameof(HasRecords));
            OnPropertyChanged(nameof(HasNoRecords));
            SelectedRecord = record;
            StatusMessage = GetCreateSuccessMessage(record);
            CloseDialog();
        }
        catch (Exception exception)
        {
            DialogMessage = exception.Message;
        }
    }

    private void ReplaceSelectedRecord(CompanyManagementRecord updatedRecord)
    {
        var index = Records.IndexOf(SelectedRecord);
        if (index < 0)
            throw new InvalidOperationException($"Không tìm thấy bản ghi {SelectedRecord.Id}.");

        Records[index] = updatedRecord;
        SelectedRecord = updatedRecord;
    }

    private void CloseDialog()
    {
        IsActionDialogOpen = false;
        IsCreateDialogOpen = false;
        _pendingAction = null;
        ActionReason = string.Empty;
        DialogMessage = string.Empty;
        OnPropertyChanged(nameof(PendingActionLabel));
        OnPropertyChanged(nameof(PendingConfirmationText));
        OnPropertyChanged(nameof(IsPendingReasonRequired));
    }

    private void SaveElectronicContract()
    {
        var record = SelectedRecord;
        if (string.IsNullOrWhiteSpace(record.ElectronicContent))
            throw new InvalidOperationException("Hợp đồng đang chọn chưa có nội dung điện tử để lưu.");

        var safeTitle = string.Join("_", record.Title.Split(Path.GetInvalidFileNameChars(),
            StringSplitOptions.RemoveEmptyEntries));
        var dialog = new SaveFileDialog
        {
            Title = "Lưu hợp đồng điện tử",
            Filter = "Văn bản UTF-8 (*.txt)|*.txt",
            FileName = $"{record.Id}_{safeTitle}.txt",
            DefaultExt = ".txt",
            AddExtension = true
        };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            File.WriteAllText(dialog.FileName, BuildElectronicContractText(record),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            StatusMessage = $"Đã lưu hợp đồng điện tử ra tệp: {dialog.FileName}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            StatusMessage = $"Không thể lưu hợp đồng điện tử: {exception.Message}";
        }
    }

    protected static string BuildElectronicContractText(CompanyManagementRecord record)
    {
        var content = new StringBuilder()
            .AppendLine("HỢP ĐỒNG ĐIỆN TỬ - BẢN XEM TRƯỚC")
            .AppendLine($"Mã hợp đồng: {record.Id}")
            .AppendLine($"Tên hợp đồng: {record.Title}")
            .AppendLine($"Trạng thái: {record.Status}")
            .AppendLine($"Các bên: {record.Subtitle}")
            .AppendLine()
            .AppendLine("THÔNG TIN HỢP ĐỒNG")
            ;
        foreach (var detail in record.Details)
            content.AppendLine($"{detail.Label}: {detail.Value}");
        return content.AppendLine()
            .AppendLine("NỘI DUNG VÀ ĐIỀU KHOẢN")
            .AppendLine(record.ElectronicContent)
            .ToString();
    }

    protected void ReplaceRecords(IEnumerable<CompanyManagementRecord> records)
    {
        Records.Clear();
        foreach (var record in records)
            Records.Add(record);
        SelectedRecord = Records.FirstOrDefault() ?? EmptyRecord;
        OnPropertyChanged(nameof(HasRecords));
        OnPropertyChanged(nameof(HasNoRecords));
        OnPropertyChanged(nameof(AvailableActions));
        OnPropertyChanged(nameof(HasNoAvailableActions));
        OnPropertyChanged(nameof(HasElectronicContract));
    }

    private static CompanyManagementRecord EmptyRecord { get; } =
        new(Guid.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty,
            Array.Empty<CompanyManagementDetail>(), Array.Empty<CompanyManagementAction>());
}

