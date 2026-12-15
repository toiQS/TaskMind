using System.Collections.ObjectModel;
using System.Globalization;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffRecruitmentViewModel : ViewModelBase
{
    private readonly IStaffRecruitmentApiService _api;
    private readonly Guid? _expectedCompanyId;
    private StaffRecruitmentCandidateApplication? _selectedCandidateApplication;
    private string _statusMessage = string.Empty;
    private bool _canManageRecruitment;
    private bool _isLoaded;

    public StaffRecruitmentViewModel(
        StaffUserContext? currentUser = null,
        IStaffRecruitmentApiService? api = null,
        Guid? expectedCompanyId = null)
    {
        CurrentUser = currentUser ?? new(
            "Nguyễn Hoàng Yến",
            "yen.nguyen@example.com",
            "Nhân viên",
            StaffPositionLevel.Staff,
            "Công ty");
        if (!Enum.IsDefined(CurrentUser.PositionLevel))
            throw new ArgumentOutOfRangeException(nameof(currentUser), "Cấp bậc nhân sự không được hỗ trợ.");

        _api = api ?? StaffRecruitmentApiService.Shared;
        if (expectedCompanyId == Guid.Empty)
            throw new ArgumentException("Mã công ty không hợp lệ.", nameof(expectedCompanyId));
        _expectedCompanyId = expectedCompanyId;
        CandidateApplications = [];
        LoadCommand = new AsyncRelayCommand(LoadAsync);
        MarkUnderReviewCommand = new AsyncRelayCommand(() => TransitionSelectedApplicationAsync("UnderReview"));
        ShortlistCommand = new AsyncRelayCommand(() => TransitionSelectedApplicationAsync("Shortlisted"));
        AcceptCommand = new AsyncRelayCommand(() => TransitionSelectedApplicationAsync("Accepted"));
        RejectCommand = new AsyncRelayCommand(() => TransitionSelectedApplicationAsync("Rejected"));
        InviteSuccessfulApplicantCommand = new AsyncRelayCommand(InviteSuccessfulApplicantAsync);
    }

    public ObservableCollection<StaffRecruitmentCandidateApplication> CandidateApplications { get; }
    public StaffUserContext CurrentUser { get; }
    public bool CanManageRecruitment => _canManageRecruitment;
    public bool IsAccessDenied => _isLoaded && !CanManageRecruitment;
    public bool IsLoading => !_isLoaded && string.IsNullOrEmpty(StatusMessage);
    public string PageTitle => "Quản trị tuyển dụng";
    public int PendingCandidateCount => CandidateApplications.Count(application =>
        application.Status is "Submitted" or "UnderReview");
    public string DataNotice => CanManageRecruitment
        ? "DỮ LIỆU TỪ TASKMIND API"
        : "QUYỀN VÀ DỮ LIỆU ĐƯỢC XÁC MINH QUA TASKMIND API";
    public string AccessNotice => !_isLoaded
        ? "Đang kiểm tra quyền quản trị tuyển dụng..."
        : CanManageRecruitment
            ? "Bạn được cấp quyền quản trị tuyển dụng bởi Admin công ty."
            : "Bạn chưa được Admin công ty cấp quyền quản trị tuyển dụng.";

    public StaffRecruitmentCandidateApplication? SelectedCandidateApplication
    {
        get => _selectedCandidateApplication;
        set
        {
            if (!SetProperty(ref _selectedCandidateApplication, value))
                return;

            OnPropertyChanged(nameof(CanMarkUnderReview));
            OnPropertyChanged(nameof(CanShortlist));
            OnPropertyChanged(nameof(CanAccept));
            OnPropertyChanged(nameof(CanReject));
            OnPropertyChanged(nameof(CanInviteSuccessfulApplicant));
        }
    }

    public bool CanMarkUnderReview => CanManageRecruitment &&
        SelectedCandidateApplication?.Status == "Submitted";
    public bool CanShortlist => CanManageRecruitment &&
        SelectedCandidateApplication is { Status: not ("Shortlisted" or "Accepted" or "Rejected") };
    public bool CanAccept => CanManageRecruitment &&
        SelectedCandidateApplication is { Status: not ("Accepted" or "Rejected") };
    public bool CanReject => CanManageRecruitment &&
        SelectedCandidateApplication is { Status: not ("Accepted" or "Rejected") };
    public bool CanInviteSuccessfulApplicant => CanManageRecruitment &&
        SelectedCandidateApplication is { Status: "Accepted", IsInvited: false };

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
            {
                OnPropertyChanged(nameof(HasStatusMessage));
                OnPropertyChanged(nameof(IsLoading));
            }
        }
    }

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public AsyncRelayCommand LoadCommand { get; }
    public AsyncRelayCommand MarkUnderReviewCommand { get; }
    public AsyncRelayCommand ShortlistCommand { get; }
    public AsyncRelayCommand AcceptCommand { get; }
    public AsyncRelayCommand RejectCommand { get; }
    public AsyncRelayCommand InviteSuccessfulApplicantCommand { get; }

    public async Task LoadAsync()
    {
        if (_isLoaded)
            return;

        StatusMessage = string.Empty;
        OnPropertyChanged(nameof(IsLoading));
        RecruitmentAccessResponse access;
        try
        {
            access = await _api.GetMyRecruitmentAccessAsync();
        }
        catch (TaskMindApiException exception)
        {
            _canManageRecruitment = false;
            _isLoaded = true;
            StatusMessage = $"Không thể xác minh quyền tuyển dụng: {exception.Message}";
            NotifyAccessChanged();
            return;
        }

        if (!access.CanManageRecruitment)
        {
            _canManageRecruitment = false;
            _isLoaded = true;
            NotifyAccessChanged();
            return;
        }
        if (access.CompanyId is not { } companyId || companyId == Guid.Empty)
        {
            _isLoaded = true;
            StatusMessage = "Không thể tải dữ liệu tuyển dụng: API không trả về mã công ty được cấp quyền.";
            NotifyAccessChanged();
            return;
        }
        if (_expectedCompanyId.HasValue && _expectedCompanyId.Value != companyId)
        {
            _isLoaded = true;
            StatusMessage = "Không thể tải dữ liệu tuyển dụng: phiên đăng nhập không khớp với công ty được cấp quyền.";
            NotifyAccessChanged();
            return;
        }

        _canManageRecruitment = true;
        NotifyAccessChanged();
        try
        {
            var applications = await _api.ListApplicationsAsync(companyId);
            CandidateApplications.Clear();
            foreach (var application in applications)
            {
                CandidateApplications.Add(new StaffRecruitmentCandidateApplication(
                    application.Id,
                    application.CandidateName,
                    application.JobTitle,
                    application.AppliedAtUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.CurrentCulture),
                    application.Status));
            }
            SelectedCandidateApplication = CandidateApplications.FirstOrDefault();
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể tải hồ sơ tuyển dụng: {exception.Message}";
        }
        _isLoaded = true;
        NotifyAccessChanged();
    }

    private async Task TransitionSelectedApplicationAsync(string status)
    {
        if (!CanManageRecruitment)
            throw new UnauthorizedAccessException("Bạn chưa được cấp quyền quản trị tuyển dụng.");
        if (SelectedCandidateApplication is not { } application)
            throw new InvalidOperationException("Chưa chọn hồ sơ ứng tuyển cần xử lý.");

        try
        {
            await _api.TransitionApplicationAsync(application.Id, status);
            ReplaceSelectedApplication(application with { Status = status });
            StatusMessage = status switch
            {
                "UnderReview" => $"Đã chuyển hồ sơ {application.CandidateName} sang trạng thái đang xem xét.",
                "Shortlisted" => $"Đã đưa {application.CandidateName} vào vòng phỏng vấn.",
                "Accepted" => $"Đã chấp nhận hồ sơ {application.CandidateName}.",
                "Rejected" => $"Đã từ chối hồ sơ {application.CandidateName}.",
                _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Trạng thái tuyển dụng không được hỗ trợ.")
            };
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể cập nhật hồ sơ: {exception.Message}";
        }
    }

    private async Task InviteSuccessfulApplicantAsync()
    {
        if (!CanManageRecruitment)
            throw new UnauthorizedAccessException("Bạn chưa được cấp quyền quản trị tuyển dụng.");
        if (SelectedCandidateApplication is not { Status: "Accepted", IsInvited: false } application)
            throw new InvalidOperationException("Chỉ có thể mời ứng viên đã được chấp nhận và chưa gửi lời mời.");

        try
        {
            await _api.InviteSuccessfulApplicantAsync(application.Id);
            ReplaceSelectedApplication(application with { IsInvited = true });
            StatusMessage = $"Đã gửi lời mời gia nhập cho {application.CandidateName}.";
        }
        catch (TaskMindApiException exception)
        {
            StatusMessage = $"Không thể gửi lời mời: {exception.Message}";
        }
    }

    private void ReplaceSelectedApplication(StaffRecruitmentCandidateApplication updated)
    {
        var index = CandidateApplications.IndexOf(SelectedCandidateApplication!);
        if (index < 0)
            throw new InvalidOperationException($"Không tìm thấy hồ sơ {updated.Id}.");

        CandidateApplications[index] = updated;
        SelectedCandidateApplication = updated;
        OnPropertyChanged(nameof(PendingCandidateCount));
    }

    private void NotifyAccessChanged()
    {
        OnPropertyChanged(nameof(CanManageRecruitment));
        OnPropertyChanged(nameof(IsAccessDenied));
        OnPropertyChanged(nameof(IsLoading));
        OnPropertyChanged(nameof(DataNotice));
        OnPropertyChanged(nameof(AccessNotice));
        OnPropertyChanged(nameof(CanMarkUnderReview));
        OnPropertyChanged(nameof(CanShortlist));
        OnPropertyChanged(nameof(CanAccept));
        OnPropertyChanged(nameof(CanReject));
        OnPropertyChanged(nameof(CanInviteSuccessfulApplicant));
    }
}
