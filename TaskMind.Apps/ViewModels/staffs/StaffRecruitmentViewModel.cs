using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffRecruitmentViewModel : ViewModelBase
{
    private StaffRecruitmentCandidateApplication? _selectedCandidateApplication;
    private string _statusMessage = string.Empty;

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

        CandidateApplications = CanManageRecruitment
            ? new ObservableCollection<StaffRecruitmentCandidateApplication>(CreateCandidateApplications())
            : [];
        _selectedCandidateApplication = CandidateApplications.FirstOrDefault();
        MarkUnderReviewCommand = new RelayCommand(_ => TransitionSelectedApplication("UnderReview"));
        ShortlistCommand = new RelayCommand(_ => TransitionSelectedApplication("Shortlisted"));
        AcceptCommand = new RelayCommand(_ => TransitionSelectedApplication("Accepted"));
        RejectCommand = new RelayCommand(_ => TransitionSelectedApplication("Rejected"));
        InviteSuccessfulApplicantCommand = new RelayCommand(_ => InviteSuccessfulApplicant());
    }

    public ObservableCollection<StaffRecruitmentCandidateApplication> CandidateApplications { get; }
    public StaffUserContext CurrentUser { get; }
    public bool CanManageRecruitment => CurrentUser.CanManageRecruitment;
    public bool IsAccessDenied => !CanManageRecruitment;
    public string PageTitle => CanManageRecruitment ? "Quản trị tuyển dụng" : "Tuyển dụng";
    public int PendingCandidateCount => CandidateApplications.Count(application =>
        application.Status is "Submitted" or "UnderReview");
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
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
    public bool CanInviteSuccessfulApplicant => CanManageRecruitment &&
        SelectedCandidateApplication is { Status: "Accepted", IsInvited: false };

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

    private void TransitionSelectedApplication(string status)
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

        var index = CandidateApplications.IndexOf(application);
        if (index < 0)
            throw new InvalidOperationException($"Không tìm thấy hồ sơ {application.Id}.");

        var updatedApplication = application with { Status = status };
        CandidateApplications[index] = updatedApplication;
        SelectedCandidateApplication = updatedApplication;
        OnPropertyChanged(nameof(PendingCandidateCount));
        StatusMessage = status switch
        {
            "UnderReview" => $"Đã chuyển hồ sơ {application.CandidateName} sang trạng thái đang xem xét trong bản xem trước.",
            "Shortlisted" => $"Đã đưa {application.CandidateName} vào vòng phỏng vấn trong bản xem trước.",
            "Accepted" => $"Đã chấp nhận hồ sơ {application.CandidateName} trong bản xem trước.",
            "Rejected" => $"Đã từ chối hồ sơ {application.CandidateName} trong bản xem trước.",
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Quyết định tuyển dụng không được hỗ trợ.")
        };
    }

    private void InviteSuccessfulApplicant()
    {
        EnsureCanManageRecruitment();
        if (SelectedCandidateApplication is not { Status: "Accepted", IsInvited: false } application)
            throw new InvalidOperationException("Chỉ có thể mời ứng viên đã được chấp nhận và chưa gửi lời mời.");

        var index = CandidateApplications.IndexOf(application);
        if (index < 0)
            throw new InvalidOperationException($"Không tìm thấy hồ sơ {application.Id}.");

        var updatedApplication = application with { IsInvited = true };
        CandidateApplications[index] = updatedApplication;
        SelectedCandidateApplication = updatedApplication;
        StatusMessage = $"Đã ghi nhận lời mời gia nhập cho {application.CandidateName} trong bản xem trước.";
    }

    private void EnsureCanManageRecruitment()
    {
        if (!CanManageRecruitment)
            throw new UnauthorizedAccessException("Chỉ nhân sự cấp Quản lý trở lên mới được quản trị tuyển dụng.");
    }

    private static StaffRecruitmentCandidateApplication[] CreateCandidateApplications() =>
    [
        new(Guid.NewGuid(), "Nguyễn Minh Anh", "minhanh.nguyen@example.com", "Product Designer",
            "Hôm nay, 09:14", "Submitted", "3 năm kinh nghiệm thiết kế sản phẩm.",
            "Figma · UX Research · Design System"),
        new(Guid.NewGuid(), "Trần Quốc Huy", "quochuy.tran@example.com", "Backend Developer",
            "Hôm nay, 08:42", "UnderReview", "5 năm phát triển dịch vụ .NET và hệ thống phân tán.",
            "C# · ASP.NET Core · PostgreSQL · Docker"),
        new(Guid.NewGuid(), "Lê Thu Hà", "thuha.le@example.com", "Product Designer",
            "Hôm qua, 15:30", "Shortlisted", "4 năm thiết kế ứng dụng web và di động.",
            "Figma · Prototyping · Accessibility"),
        new(Guid.NewGuid(), "Phạm Gia Bảo", "giabao.pham@example.com", "QA Engineer",
            "Hôm qua, 11:10", "Accepted", "2 năm kiểm thử tự động và kiểm thử API.",
            "Playwright · API Testing · SQL"),
        new(Guid.NewGuid(), "Võ Ngọc Mai", "ngocmai.vo@example.com", "Backend Developer",
            "02/12/2026, 16:20", "Rejected", "Kinh nghiệm phát triển ứng dụng doanh nghiệp.",
            "Java · Spring · MySQL")
    ];
}

