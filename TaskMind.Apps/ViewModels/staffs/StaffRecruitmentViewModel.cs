using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffRecruitmentViewModel : ViewModelBase
{
    private StaffRecruitmentCandidateApplication? _selectedCandidateApplication;
    private string _statusMessage = string.Empty;
    private string _dataNotice = "Đang tải hồ sơ tuyển dụng từ API...";
    private Guid? _companyId;
    private bool? _apiCanManageRecruitment;

    public StaffRecruitmentViewModel(StaffUserContext? currentUser = null)
    {
        CurrentUser = currentUser ?? new(
            "Nguyễn Hoàng Yến",
            "yen.nguyen@example.com",
            "Quản lý dự án",
            StaffPositionLevel.Manager,
            "Công ty GreenTech");
        if (!Enum.IsDefined(CurrentUser.PositionLevel))
            throw new ArgumentOutOfRangeException(nameof(currentUser), "Cấp bậc nhân sự không được hỗ trợ.");

        CandidateApplications = [];
        _selectedCandidateApplication = CandidateApplications.FirstOrDefault();
        MarkUnderReviewCommand = new RelayCommand(_ => TransitionSelectedApplication("UnderReview"));
        ShortlistCommand = new RelayCommand(_ => TransitionSelectedApplication("Shortlisted"));
        AcceptCommand = new RelayCommand(_ => TransitionSelectedApplication("Accepted"));
        RejectCommand = new RelayCommand(_ => TransitionSelectedApplication("Rejected"));
        InviteSuccessfulApplicantCommand = new RelayCommand(_ => InviteSuccessfulApplicant());
        _ = LoadAsync();
    }
    public ObservableCollection<StaffRecruitmentCandidateApplication> CandidateApplications { get; }
    public StaffUserContext CurrentUser { get; }
    public bool CanManageRecruitment => _apiCanManageRecruitment ?? CurrentUser.CanManageRecruitment;
    public bool IsAccessDenied => !CanManageRecruitment;
    public string PageTitle => CanManageRecruitment ? "Quản trị tuyển dụng" : "Tuyển dụng";
    public int PendingCandidateCount => CandidateApplications.Count(application =>
        application.Status is "Submitted" or "UnderReview");
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }
    public string AccessNotice => CanManageRecruitment
        ? $"Quản trị tuyển dụng được bật cho {CurrentUser.PositionTitle} (cấp Quản lý trở lên)."
        : "Chỉ nhân sự cấp Quản lý trở lên mới được xem và xử lý hồ sơ tuyển dụng.";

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
    public bool CanInviteSuccessfulApplicant => false;

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public RelayCommand MarkUnderReviewCommand { get; }
    public RelayCommand ShortlistCommand { get; }
    public RelayCommand AcceptCommand { get; }
    public RelayCommand RejectCommand { get; }
    public RelayCommand InviteSuccessfulApplicantCommand { get; }

    private async void TransitionSelectedApplication(string status)
    {
        EnsureCanManageRecruitment();
        if (SelectedCandidateApplication is not { } application)
            throw new InvalidOperationException("Chưa chọn hồ sơ ứng tuyển cần xử lý.");
        if (application.Status is "Accepted" or "Rejected")
        {
            StatusMessage = "Hồ sơ đã được xử lý hoàn tất và không thể thay đổi.";
            return;
        }
        if (status is not ("UnderReview" or "Shortlisted" or "Accepted" or "Rejected"))
            throw new ArgumentOutOfRangeException(nameof(status), status, "Quyết định tuyển dụng không được hỗ trợ.");

        try
        {
            var response = await ApiServices.Shared.PostAsync<JobApplicationResponse>(
                $"job-applications/{application.Id:D}/status-transitions",
                new { status });
            if (!response.Succeeded || response.Data is null)
            {
                StatusMessage = response.Message;
                return;
            }

            var index = CandidateApplications.IndexOf(application);
            if (index < 0)
                return;
            var updatedApplication = application with { Status = response.Data.Status };
            CandidateApplications[index] = updatedApplication;
            SelectedCandidateApplication = updatedApplication;
            OnPropertyChanged(nameof(PendingCandidateCount));
            StatusMessage = response.Message;
        }
        catch (HttpRequestException exception)
        {
            StatusMessage = exception.Message;
        }
        catch (TaskCanceledException)
        {
            StatusMessage = "Yêu cầu cập nhật hồ sơ đã hết thời gian chờ.";
        }
    }

    private void InviteSuccessfulApplicant()
    {
        EnsureCanManageRecruitment();
        StatusMessage = "API yêu cầu email ứng viên để gửi lời mời, nhưng hồ sơ ứng tuyển không trả về email.";
    }

    private void EnsureCanManageRecruitment()
    {
        if (!CanManageRecruitment)
            throw new UnauthorizedAccessException("Chỉ nhân sự cấp Quản lý trở lên mới được quản trị tuyển dụng.");
    }

    private async Task LoadAsync()
    {
        try
        {
            var access = await ApiServices.Shared.GetAsync<RecruitmentAccessResponse>("me/recruitment-access");
            if (!access.Succeeded || access.Data is null)
            {
                DataNotice = access.Message;
                return;
            }

            _companyId = access.Data.CompanyId;
            _apiCanManageRecruitment = access.Data.CanManageRecruitment;
            OnPropertyChanged(nameof(CanManageRecruitment));
            OnPropertyChanged(nameof(IsAccessDenied));
            OnPropertyChanged(nameof(PageTitle));
            OnPropertyChanged(nameof(AccessNotice));
            OnPropertyChanged(nameof(CanMarkUnderReview));
            OnPropertyChanged(nameof(CanShortlist));
            OnPropertyChanged(nameof(CanAccept));
            OnPropertyChanged(nameof(CanReject));
            OnPropertyChanged(nameof(CanInviteSuccessfulApplicant));
            if (!access.Data.CanManageRecruitment || _companyId is null)
            {
                DataNotice = "API không cấp quyền tuyển dụng cho tài khoản hiện tại.";
                return;
            }

            var response = await ApiServices.Shared.GetAsync<ApplicationPage>(
                $"companies/{_companyId.Value:D}/job-applications?page=1&pageSize=100");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            CandidateApplications.Clear();
            foreach (var application in response.Data.Items)
            {
                CandidateApplications.Add(new(
                    application.Id,
                    application.ApplicantName,
                    "",
                    "",
                    application.AppliedAt.ToLocalTime().ToString("g"),
                    application.Status,
                    "",
                    ""));
            }
            SelectedCandidateApplication = CandidateApplications.FirstOrDefault();
            OnPropertyChanged(nameof(PendingCandidateCount));
            DataNotice = "Hồ sơ ứng tuyển được tải từ API. Email, vị trí và thông tin kinh nghiệm không có trong DTO.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải hồ sơ tuyển dụng đã hết thời gian chờ.";
        }
    }

    public sealed record RecruitmentAccessResponse(Guid? CompanyId, bool CanManageRecruitment);
    public sealed record ApplicationPage(
        IReadOnlyList<JobApplicationResponse> Items, int Page, int PageSize, int TotalCount);
    public sealed record JobApplicationResponse(
        Guid Id, Guid JobPostingId, string ApplicantName, string Status, DateTimeOffset AppliedAt);
}
