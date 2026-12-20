using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyCollaborationRequestsViewModel : ViewModelBase
{
    private CompanyCollaborationRequest? _selectedRequest;
    private string _statusMessage = string.Empty;
    private string _dataNotice = "Đang tải dữ liệu từ API...";
    private readonly Guid? _companyId = CompanyApiContext.CompanyId;

    public CompanyCollaborationRequestsViewModel(bool canManageRequests = true)
    {
        CanManageRequests = canManageRequests;
        Requests = [];
        Requests.CollectionChanged += (_, _) => OnPropertyChanged(nameof(PendingRequestCount));
        _selectedRequest = Requests.FirstOrDefault();
        AcceptRequestCommand = new RelayCommand(parameter => UpdateRequestStatus(
            parameter, CompanyCollaborationRequestStatus.Accepted));
        RejectRequestCommand = new RelayCommand(parameter => UpdateRequestStatus(
            parameter, CompanyCollaborationRequestStatus.Rejected));
        _ = LoadAsync();
    }

    public ObservableCollection<CompanyCollaborationRequest> Requests { get; }
    public bool CanManageRequests { get; }
    public int PendingRequestCount => Requests.Count(request =>
        request.Status == CompanyCollaborationRequestStatus.Pending);
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool CanInteractWithSelectedRequest =>
        CanManageRequests && SelectedRequest?.Status == CompanyCollaborationRequestStatus.Pending;
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }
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

        _ = DecideAsync(request, status);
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
            var page = await CompanyApiContext.GetRequiredAsync<CompanyApiContext.Page<CollaborationDto>>(
                $"companies/{companyId:D}/collaboration-requests");
            Requests.Clear();
            foreach (var item in page.Items)
                Requests.Add(ToRequest(item));
            SelectedRequest = Requests.FirstOrDefault();
            DataNotice = "DỮ LIỆU TỪ API";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            DataNotice = exception.Message;
        }
    }

    private async Task DecideAsync(CompanyCollaborationRequest request, CompanyCollaborationRequestStatus status)
    {
        if (_companyId is not { } companyId)
        {
            StatusMessage = "Không tìm thấy mã công ty trong phiên đăng nhập.";
            return;
        }

        try
        {
            await CompanyApiContext.PatchRequiredAsync<OperationResponse>(
                $"companies/{companyId:D}/collaboration-requests/{request.Id:D}/decision",
                new
                {
                    Decision = status == CompanyCollaborationRequestStatus.Accepted ? "Accepted" : "Rejected",
                    Note = string.Empty
                });
            var updatedRequest = request with { Status = status };
            var index = Requests.IndexOf(request);
            if (index >= 0)
                Requests[index] = updatedRequest;
            SelectedRequest = updatedRequest;
            StatusMessage = status == CompanyCollaborationRequestStatus.Accepted
                ? $"Đã chấp nhận “{request.Title}”."
                : $"Đã từ chối “{request.Title}”.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            StatusMessage = exception.Message;
        }
    }

    private static CompanyCollaborationRequest ToRequest(CollaborationDto item)
    {
        var type = Enum.TryParse<CompanyCollaborationRequestType>(item.Type, true, out var parsedType)
            ? parsedType
            : CompanyCollaborationRequestType.ExternalRequest;
        var status = Enum.TryParse<CompanyCollaborationRequestStatus>(item.Status, true, out var parsedStatus)
            ? parsedStatus
            : CompanyCollaborationRequestStatus.Pending;
        return new(item.Id, type, item.Title, item.SenderCompanyName, item.ProjectId?.ToString() ?? string.Empty,
            item.Description, item.CreatedAtUtc.ToLocalTime().ToString("dd/MM/yyyy"), status);
    }

    private sealed record CollaborationDto(
        Guid Id, Guid SenderCompanyId, string SenderCompanyName, Guid RecipientCompanyId,
        Guid? ProjectId, string Type, string Title, string Description, string Status,
        string DecisionReason, DateTimeOffset CreatedAtUtc);
    private sealed record OperationResponse(Guid? Id, string Status, string Message);
}
