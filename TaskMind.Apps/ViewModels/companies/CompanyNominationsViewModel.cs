using System.Collections.ObjectModel;
using System.Collections.Specialized;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyNominationsViewModel : ViewModelBase
{
    public const string DemoCompanyName = "Công ty Cổ phần Sao Mai";

    private readonly string _companyName;
    private CompanyStudentNomination? _selectedNomination;
    private CompanyStudentNominationStatus? _pendingStatus;
    private string _decisionReason = string.Empty;
    private string _dialogMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isDecisionDialogOpen;

    public CompanyNominationsViewModel(string companyName = DemoCompanyName)
    {
        if (string.IsNullOrWhiteSpace(companyName))
            throw new ArgumentException("Tên doanh nghiệp không hợp lệ.", nameof(companyName));

        _companyName = companyName.Trim();
        Nominations = [];
        AddDemoNomination(new(Guid.NewGuid(), "Nguyễn Minh Anh", "HV001", "Trung tâm Kỹ năng Mở",
                "K2026", "2026-2027", "Product Designer",
                "UI/UX, Figma, Prototype, nghiên cứu người dùng",
                "Điểm trung bình 8,8/10; đồ án prototype đạt loại xuất sắc.",
                "Cô Minh · Cố vấn chương trình", "02/12/2026",
                CompanyStudentNominationStatus.Pending));
        AddDemoNomination(new(Guid.NewGuid(), "Trần Quốc Bảo", "HV002", "Học viện Công nghệ Sao Việt",
                "K2025", "2025-2026", "Backend Developer",
                "C#, .NET, SQL, REST API",
                "Hoàn thành dự án API quản lý lớp học; điểm đánh giá kỹ thuật 8,5/10.",
                "Thầy Quang · Trưởng bộ môn", "01/12/2026",
                CompanyStudentNominationStatus.Pending));
        AddDemoNomination(new(Guid.NewGuid(), "Lê Thu Hà", "HV003", "Trung tâm Kỹ năng Mở",
                "K2026", "2026-2027", "Junior .NET Developer",
                "C#, LINQ, SQL Server, Git",
                "Kết quả học phần .NET 9,0/10; có sản phẩm thực hành cá nhân.",
                "Cô Minh · Cố vấn chương trình", "28/11/2026",
                CompanyStudentNominationStatus.InterviewInvited));
        AddDemoNomination(new(Guid.NewGuid(), "Phạm Gia Huy", "HV004", "Cao đẳng Kỹ thuật Đông Nam",
                "K2025", "2025-2026", "QA Tester",
                "Kiểm thử phần mềm, viết test case, Jira",
                "Thực hiện đồ án kiểm thử ứng dụng thương mại điện tử.",
                "Thầy Hoàng · Giảng viên hướng dẫn", "25/11/2026",
                CompanyStudentNominationStatus.Rejected,
                "Vị trí phù hợp chưa có nhu cầu tuyển trong đợt này."));
        foreach (var nomination in CompanyStudentNominationStore.Nominations.Where(IsVisibleToCompany))
            Nominations.Add(nomination);
        _selectedNomination = Nominations.FirstOrDefault();
        CompanyStudentNominationStore.Nominations.CollectionChanged += OnSharedNominationsChanged;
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
    }

    private void AddDemoNomination(CompanyStudentNomination nomination)
    {
        if (!CompanyStudentNominationStore.Nominations.Any(item => item.Id == nomination.Id))
            CompanyStudentNominationStore.Nominations.Add(nomination);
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
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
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

        var index = CompanyStudentNominationStore.Nominations.IndexOf(nomination);
        if (index < 0)
            throw new InvalidOperationException($"Không tìm thấy đề cử {nomination.Id}.");

        var updatedNomination = nomination with
        {
            Status = status,
            DecisionReason = status == CompanyStudentNominationStatus.Rejected
                ? DecisionReason.Trim()
                : null
        };
        CompanyStudentNominationStore.Nominations[index] = updatedNomination;
        SelectedNomination = updatedNomination;
        StatusMessage = status == CompanyStudentNominationStatus.InterviewInvited
            ? $"Đã gửi lời mời phỏng vấn cho {nomination.StudentName} trong bản xem trước."
            : $"Đã từ chối đề cử {nomination.StudentName} trong bản xem trước.";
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

    private bool IsVisibleToCompany(CompanyStudentNomination nomination) =>
        nomination.Status != CompanyStudentNominationStatus.AwaitingSchoolReview &&
        string.Equals(nomination.TargetCompanyLabel, _companyName, StringComparison.OrdinalIgnoreCase);

    private void OnSharedNominationsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        if (args.Action == NotifyCollectionChangedAction.Add && args.NewItems is not null)
        {
            foreach (CompanyStudentNomination nomination in args.NewItems)
            {
                if (IsVisibleToCompany(nomination) && Nominations.All(item => item.Id != nomination.Id))
                    Nominations.Add(nomination);
            }
        }
        else if (args.Action == NotifyCollectionChangedAction.Replace &&
                 args.NewItems is not null &&
                 args.OldItems is not null)
        {
            for (var index = 0; index < args.NewItems.Count; index++)
            {
                var updated = (CompanyStudentNomination)args.NewItems[index]!;
                var visibleIndex = Nominations.ToList().FindIndex(item => item.Id == updated.Id);
                if (visibleIndex >= 0 && IsVisibleToCompany(updated))
                    Nominations[visibleIndex] = updated;
                else if (visibleIndex >= 0)
                    Nominations.RemoveAt(visibleIndex);
                else if (IsVisibleToCompany(updated))
                    Nominations.Add(updated);
            }
        }
        else if (args.Action == NotifyCollectionChangedAction.Remove && args.OldItems is not null)
        {
            foreach (CompanyStudentNomination nomination in args.OldItems)
            {
                var visibleIndex = Nominations.ToList().FindIndex(item => item.Id == nomination.Id);
                if (visibleIndex >= 0)
                    Nominations.RemoveAt(visibleIndex);
            }
        }

        if (SelectedNomination is not null &&
            Nominations.All(item => item.Id != SelectedNomination.Id))
            SelectedNomination = Nominations.FirstOrDefault();
    }
}
