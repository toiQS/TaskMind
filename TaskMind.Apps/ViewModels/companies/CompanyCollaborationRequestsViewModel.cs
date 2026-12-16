using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyCollaborationRequestsViewModel : ViewModelBase
{
    private CompanyCollaborationRequest? _selectedRequest;
    private string _statusMessage = string.Empty;

    public CompanyCollaborationRequestsViewModel(bool canManageRequests = true)
    {
        CanManageRequests = canManageRequests;
        Requests =
        [
            new(Guid.NewGuid(), CompanyCollaborationRequestType.ProjectInvitation,
                "Mời tham gia dự án nền tảng năng lượng xanh", "Công ty Sao Mai",
                "Nền tảng năng lượng xanh",
                "Mời đội ngũ GreenTech phối hợp phát triển mô-đun theo dõi mức tiêu thụ năng lượng.",
                "02/12/2026", CompanyCollaborationRequestStatus.Pending),
            new(Guid.NewGuid(), CompanyCollaborationRequestType.ExternalRequest,
                "Đề nghị hợp tác tư vấn giải pháp", "Công ty Ánh Dương",
                "Hệ thống quản lý năng lượng nhà máy",
                "Đề nghị trao đổi về phạm vi, tiến độ và đội ngũ cho dự án triển khai hệ thống quản lý năng lượng.",
                "01/12/2026", CompanyCollaborationRequestStatus.Pending),
            new(Guid.NewGuid(), CompanyCollaborationRequestType.ProjectInvitation,
                "Mời tham gia dự án chuyển đổi số", "Công ty Minh Phát",
                "Cổng dịch vụ khách hàng",
                "Lời mời phối hợp xây dựng cổng dịch vụ khách hàng doanh nghiệp.",
                "27/11/2026", CompanyCollaborationRequestStatus.Accepted)
        ];
        Requests.CollectionChanged += (_, _) => OnPropertyChanged(nameof(PendingRequestCount));
        _selectedRequest = Requests.FirstOrDefault();
        AcceptRequestCommand = new RelayCommand(parameter => UpdateRequestStatus(
            parameter, CompanyCollaborationRequestStatus.Accepted));
        RejectRequestCommand = new RelayCommand(parameter => UpdateRequestStatus(
            parameter, CompanyCollaborationRequestStatus.Rejected));
    }

    public ObservableCollection<CompanyCollaborationRequest> Requests { get; }
    public bool CanManageRequests { get; }
    public int PendingRequestCount => Requests.Count(request =>
        request.Status == CompanyCollaborationRequestStatus.Pending);
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool CanInteractWithSelectedRequest =>
        CanManageRequests && SelectedRequest?.Status == CompanyCollaborationRequestStatus.Pending;
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
    public string PermissionNotice => CanManageRequests
        ? "Quản trị viên doanh nghiệp có thể xem, chấp nhận hoặc từ chối các yêu cầu đang chờ."
        : "Bạn chỉ có quyền xem. Liên hệ quản trị viên doanh nghiệp để xử lý lời mời hoặc yêu cầu.";

    public CompanyCollaborationRequest? SelectedRequest
    {
        get => _selectedRequest;
        set
        {
            if (!SetProperty(ref _selectedRequest, value))
                return;

            OnPropertyChanged(nameof(CanInteractWithSelectedRequest));
        }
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

    public RelayCommand AcceptRequestCommand { get; }
    public RelayCommand RejectRequestCommand { get; }

    private void UpdateRequestStatus(object? parameter, CompanyCollaborationRequestStatus status)
    {
        if (!CanManageRequests)
            throw new UnauthorizedAccessException("Bạn chưa được cấp quyền xử lý lời mời và yêu cầu doanh nghiệp.");
        if (parameter is not CompanyCollaborationRequest request)
            throw new ArgumentException("Yêu cầu cần cập nhật không hợp lệ.", nameof(parameter));
        if (request.Status != CompanyCollaborationRequestStatus.Pending)
        {
            StatusMessage = "Chỉ có thể xử lý lời mời hoặc yêu cầu đang chờ.";
            return;
        }

        var index = Requests.IndexOf(request);
        if (index < 0)
            throw new InvalidOperationException($"Không tìm thấy yêu cầu {request.Id}.");

        var updatedRequest = request with { Status = status };
        Requests[index] = updatedRequest;
        SelectedRequest = updatedRequest;
        StatusMessage = status == CompanyCollaborationRequestStatus.Accepted
            ? $"Đã chấp nhận “{request.Title}” trong bản xem trước."
            : $"Đã từ chối “{request.Title}” trong bản xem trước.";
    }
}
