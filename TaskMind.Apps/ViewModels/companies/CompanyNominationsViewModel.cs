using System.Collections.ObjectModel;
using System.Globalization;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyNominationsViewModel : ViewModelBase
{
    private readonly Guid _companyId;
    private readonly ICompanyStudentNominationApiService _api;
    private CompanyStudentNomination? _selectedNomination;
    private CompanyStudentNominationStatus? _pendingStatus;
    private string _decisionReason = string.Empty;
    private string _dialogMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isDecisionDialogOpen;
    private bool _isLoaded;

    public CompanyNominationsViewModel(
        Guid companyId, ICompanyStudentNominationApiService? api = null)
    {
        if (companyId == Guid.Empty)
            throw new ArgumentException("Mã công ty không hợp lệ.", nameof(companyId));
        _companyId = companyId;
        _api = api ?? StudentNominationApiService.Shared;
        Nominations = [];
        Nominations.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(PendingCount));
            OnPropertyChanged(nameof(InterviewInvitedCount));
            OnPropertyChanged(nameof(RejectedCount));
            OnPropertyChanged(nameof(HasNominations));
            OnPropertyChanged(nameof(HasNoNominations));
        };
        OpenDecisionCommand = new RelayCommand(OpenDecision);
        ConfirmDecisionCommand = new AsyncRelayCommand(ConfirmDecisionAsync);
        CloseDialogCommand = new RelayCommand(_ => CloseDialog());
    }

    public ObservableCollection<CompanyStudentNomination> Nominations { get; }
    public int PendingCount => Nominations.Count(item => item.Status == CompanyStudentNominationStatus.Pending);
    public int InterviewInvitedCount => Nominations.Count(item => item.Status == CompanyStudentNominationStatus.InterviewInvited);
    public int RejectedCount => Nominations.Count(item => item.Status == CompanyStudentNominationStatus.Rejected);
    public bool HasNominations => Nominations.Count > 0;
    public bool HasNoNominations => !HasNominations;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool CanManageSelectedNomination => SelectedNomination?.CanManage == true;
    public bool HasDecisionReason => !string.IsNullOrWhiteSpace(SelectedNomination?.DecisionReason);
    public bool IsAnyDialogOpen => IsDecisionDialogOpen;
    public bool IsRejecting => _pendingStatus == CompanyStudentNominationStatus.Rejected;
    public string DataNotice => _isLoaded
        ? "DỮ LIỆU ĐỀ CỬ TỪ TASKMIND API"
        : "ĐANG TẢI ĐỀ CỬ TỪ TASKMIND API";

    public string DecisionReason
    {
        get => _decisionReason;
        set => SetProperty(ref _decisionReason, value);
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

    public string PendingActionLabel => _pendingStatus switch
    {
        CompanyStudentNominationStatus.InterviewInvited => "Mời phỏng vấn",
        CompanyStudentNominationStatus.Rejected => "Từ chối đề cử",
        _ => string.Empty
    };

    public string PendingConfirmationText => _pendingStatus switch
    {
        CompanyStudentNominationStatus.InterviewInvited =>
            $"Xác nhận mời {SelectedNomination?.StudentName} tham gia phỏng vấn cho vị trí {SelectedNomination?.TargetPosition}?",
        CompanyStudentNominationStatus.Rejected =>
            $"Xác nhận từ chối đề cử học viên {SelectedNomination?.StudentName}?",
        _ => string.Empty
    };

    public CompanyStudentNomination? SelectedNomination
    {
        get => _selectedNomination;
        set
        {
            if (!SetProperty(ref _selectedNomination, value))
                return;
            OnPropertyChanged(nameof(CanManageSelectedNomination));
            OnPropertyChanged(nameof(HasDecisionReason));
            OnPropertyChanged(nameof(PendingConfirmationText));
        }
    }

    public bool IsDecisionDialogOpen
    {
        get => _isDecisionDialogOpen;
        private set
        {
            if (SetProperty(ref _isDecisionDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public RelayCommand OpenDecisionCommand { get; }
    public AsyncRelayCommand ConfirmDecisionCommand { get; }
    public RelayCommand CloseDialogCommand { get; }

    public async Task InitializeAsync()
    {
        if (_isLoaded)
            return;

        try
        {
            var items = await _api.ListAsync(_companyId);
            Nominations.Clear();
            foreach (var item in items)
                Nominations.Add(ToModel(item));
            SelectedNomination = Nominations.FirstOrDefault();
            StatusMessage = items.Count == 0
                ? "Chưa có đề cử học viên gửi tới doanh nghiệp."
                : $"Đã tải {items.Count} đề cử học viên.";
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể tải đề cử học viên: {exception.Message}";
        }

        _isLoaded = true;
        OnPropertyChanged(nameof(DataNotice));
    }

    private void OpenDecision(object? parameter)
    {
        var status = parameter switch
        {
            "InterviewInvited" => CompanyStudentNominationStatus.InterviewInvited,
            "Rejected" => CompanyStudentNominationStatus.Rejected,
            _ => (CompanyStudentNominationStatus?)null
        };
        if (status is null)
            throw new ArgumentException("Thao tác đề cử không hợp lệ.", nameof(parameter));
        if (SelectedNomination is not { CanManage: true })
        {
            StatusMessage = "Chỉ có thể xử lý đề cử đang chờ xem xét.";
            return;
        }

        _pendingStatus = status.Value;
        DecisionReason = string.Empty;
        DialogMessage = string.Empty;
        OnPropertyChanged(nameof(IsRejecting));
        OnPropertyChanged(nameof(PendingActionLabel));
        OnPropertyChanged(nameof(PendingConfirmationText));
        IsDecisionDialogOpen = true;
    }

    private async Task ConfirmDecisionAsync()
    {
        var nomination = SelectedNomination ??
                         throw new InvalidOperationException("Chưa chọn đề cử học viên.");
        var status = _pendingStatus ??
                     throw new InvalidOperationException("Chưa chọn thao tác quản trị đề cử.");
        if (!nomination.CanManage)
        {
            DialogMessage = "Đề cử này đã được xử lý.";
            return;
        }
        if (status == CompanyStudentNominationStatus.Rejected &&
            string.IsNullOrWhiteSpace(DecisionReason))
        {
            DialogMessage = "Vui lòng nhập lý do từ chối đề cử.";
            return;
        }

        try
        {
            await _api.DecideAsync(
                _companyId,
                nomination.Id,
                status.ToString(),
                status == CompanyStudentNominationStatus.Rejected ? DecisionReason.Trim() : null);
        }
        catch (TaskMindApiException exception)
        {
            DialogMessage = $"Không thể cập nhật đề cử: {exception.Message}";
            return;
        }

        var index = Nominations.IndexOf(nomination);
        if (index < 0)
            throw new InvalidOperationException($"Không tìm thấy đề cử {nomination.Id}.");

        var updatedNomination = nomination with
        {
            Status = status,
            DecisionReason = status == CompanyStudentNominationStatus.Rejected
                ? DecisionReason.Trim()
                : null
        };
        Nominations[index] = updatedNomination;
        SelectedNomination = updatedNomination;
        StatusMessage = status == CompanyStudentNominationStatus.InterviewInvited
            ? $"Đã gửi lời mời phỏng vấn cho {nomination.StudentName}."
            : $"Đã từ chối đề cử {nomination.StudentName}.";
        CloseDialog();
    }

    private void CloseDialog()
    {
        IsDecisionDialogOpen = false;
        _pendingStatus = null;
        DecisionReason = string.Empty;
        DialogMessage = string.Empty;
        OnPropertyChanged(nameof(IsRejecting));
        OnPropertyChanged(nameof(PendingActionLabel));
        OnPropertyChanged(nameof(PendingConfirmationText));
    }

    private static CompanyStudentNomination ToModel(
        StudentNominationResponse item)
    {
        if (!Enum.TryParse<CompanyStudentNominationStatus>(item.Status, true, out var status) ||
            !Enum.IsDefined(status))
            throw new TaskMindApiException($"API trả về trạng thái đề cử không hợp lệ: {item.Status}.");

        return new CompanyStudentNomination(
            item.Id,
            item.StudentName,
            item.StudentCode,
            item.SchoolName,
            string.Empty,
            string.Empty,
            item.TargetPosition,
            item.Skills,
            item.Achievement,
            item.Source,
            item.CreatedAtUtc.ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.CurrentCulture),
            status,
            string.IsNullOrWhiteSpace(item.DecisionReason) ? null : item.DecisionReason,
            item.TargetCompanyName,
            item.StudentConsentConfirmed);
    }
}
