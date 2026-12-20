using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyNominationsViewModel : ViewModelBase
{
    public const string DemoCompanyName = "Công ty Cổ phần Sao Mai";

    private CompanyStudentNomination? _selectedNomination;
    private CompanyStudentNominationStatus? _pendingStatus;
    private string _decisionReason = string.Empty;
    private string _dialogMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isDecisionDialogOpen;
    private readonly Guid? _companyId = CompanyApiContext.CompanyId;
    private string _dataNotice = "Đang tải dữ liệu từ API...";

    public CompanyNominationsViewModel(string companyName = DemoCompanyName)
    {
        if (string.IsNullOrWhiteSpace(companyName))
            throw new ArgumentException("Tên doanh nghiệp không hợp lệ.", nameof(companyName));

        Nominations = [];
        _selectedNomination = Nominations.FirstOrDefault();
        Nominations.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(PendingCount));
            OnPropertyChanged(nameof(InterviewInvitedCount));
            OnPropertyChanged(nameof(RejectedCount));
            OnPropertyChanged(nameof(HasNominations));
            OnPropertyChanged(nameof(HasNoNominations));
        };
        OpenDecisionCommand = new RelayCommand(OpenDecision);
        ConfirmDecisionCommand = new RelayCommand(_ => ConfirmDecision());
        CloseDialogCommand = new RelayCommand(_ => CloseDialog());
        _ = LoadAsync();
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
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }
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
    public RelayCommand ConfirmDecisionCommand { get; }
    public RelayCommand CloseDialogCommand { get; }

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

    private void ConfirmDecision()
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

        _ = DecideAsync(nomination, status);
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

    private async Task LoadAsync()
    {
        if (_companyId is not { } companyId)
        {
            DataNotice = "Không tìm thấy mã công ty trong phiên đăng nhập.";
            return;
        }

        try
        {
            var page = await CompanyApiContext.GetRequiredAsync<CompanyApiContext.Page<NominationDto>>(
                $"companies/{companyId:D}/student-nominations");
            Nominations.Clear();
            foreach (var item in page.Items)
                Nominations.Add(ToNomination(item));
            SelectedNomination = Nominations.FirstOrDefault();
            DataNotice = "DỮ LIỆU TỪ API · Hồ sơ API không trả trường học, vị trí, kỹ năng hoặc thành tích.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            DataNotice = exception.Message;
        }
    }

    private async Task DecideAsync(CompanyStudentNomination nomination, CompanyStudentNominationStatus status)
    {
        if (_companyId is not { } companyId)
        {
            DialogMessage = "Không tìm thấy mã công ty trong phiên đăng nhập.";
            return;
        }

        try
        {
            var result = await CompanyApiContext.PatchRequiredAsync<NominationDto>(
                $"companies/{companyId:D}/student-nominations/{nomination.Id:D}/decision",
                new
                {
                    Decision = status == CompanyStudentNominationStatus.InterviewInvited ? "Accept" : "Reject",
                    Note = status == CompanyStudentNominationStatus.Rejected ? DecisionReason.Trim() : string.Empty
                });
            var updated = ToNomination(result);
            var index = Nominations.IndexOf(nomination);
            if (index >= 0)
                Nominations[index] = updated;
            SelectedNomination = updated;
            StatusMessage = status == CompanyStudentNominationStatus.InterviewInvited
                ? $"Đã gửi lời mời phỏng vấn cho {nomination.StudentName}."
                : $"Đã từ chối đề cử {nomination.StudentName}.";
            CloseDialog();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            DialogMessage = exception.Message;
        }
    }

    private static CompanyStudentNomination ToNomination(NominationDto item)
    {
        var status = Enum.TryParse<CompanyStudentNominationStatus>(item.Status, true, out var parsed)
            ? parsed
            : CompanyStudentNominationStatus.Pending;
        return new(item.Id, item.StudentName, item.StudentId.ToString("N")[..8], string.Empty, string.Empty,
            string.Empty, string.Empty, string.Empty, string.Empty, string.Empty,
            item.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy"), status,
            string.IsNullOrWhiteSpace(item.Message) ? null : item.Message, item.CompanyName ?? string.Empty);
    }

    private sealed record NominationDto(
        Guid Id, Guid StudentId, string StudentName, Guid? CompanyId, string? CompanyName,
        string Status, string Message, DateTimeOffset CreatedAt);
}
