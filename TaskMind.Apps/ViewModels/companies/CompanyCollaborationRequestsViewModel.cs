using System.Collections.ObjectModel;
using System.Net.Http;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyCollaborationRequestsViewModel : ViewModelBase
{
    private readonly Guid _companyId;
    private readonly ICompanyCollaborationApi _api;
    private CompanyCollaborationRequest? _selectedRequest;
    private string _statusMessage = string.Empty;
    private bool _isLoading;
    private bool _isInitialized;
    private Task? _initializationTask;

    public CompanyCollaborationRequestsViewModel(
        Guid companyId,
        bool canManageRequests = true,
        ICompanyCollaborationApi? api = null)
    {
        if (companyId == Guid.Empty)
            throw new ArgumentException("Công ty hiện tại không hợp lệ.", nameof(companyId));

        _companyId = companyId;
        _api = api ?? CompanyCollaborationApiService.Shared;
        CanManageRequests = canManageRequests;
        Requests = [];
        Requests.CollectionChanged += (_, _) => OnPropertyChanged(nameof(PendingRequestCount));
        AcceptRequestCommand = new AsyncRelayCommand(parameter =>
            DecideRequestAsync(parameter, "Accepted"));
        RejectRequestCommand = new AsyncRelayCommand(parameter =>
            DecideRequestAsync(parameter, "Rejected"));
    }

    public ObservableCollection<CompanyCollaborationRequest> Requests { get; }
    public bool CanManageRequests { get; }
    public int PendingRequestCount => Requests.Count(request =>
        request.Status == CompanyCollaborationRequestStatus.Pending);
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool CanInteractWithSelectedRequest =>
        CanManageRequests && SelectedRequest?.Status == CompanyCollaborationRequestStatus.Pending;
    public string DataNotice => _isLoading
        ? "ĐANG TẢI YÊU CẦU HỢP TÁC TỪ TASKMIND API"
        : "DỮ LIỆU YÊU CẦU HỢP TÁC ĐƯỢC ĐỒNG BỘ TỪ TASKMIND API";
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

    public AsyncRelayCommand AcceptRequestCommand { get; }
    public AsyncRelayCommand RejectRequestCommand { get; }

    public Task InitializeAsync()
    {
        if (_isInitialized || _isLoading)
            return _initializationTask ?? Task.CompletedTask;

        _isLoading = true;
        OnPropertyChanged(nameof(DataNotice));
        _initializationTask = LoadRequestsAsync();
        return _initializationTask;
    }

    private async Task LoadRequestsAsync()
    {
        try
        {
            var requests = await _api.ListIncomingAsync(_companyId);
            Requests.Clear();
            foreach (var request in requests)
                Requests.Add(Map(request));
            SelectedRequest = Requests.FirstOrDefault();
            StatusMessage = requests.Count == 0 ? "Chưa có yêu cầu hợp tác gửi đến công ty." : string.Empty;
            _isInitialized = true;
        }
        catch (Exception exception) when (IsApiFailure(exception))
        {
            StatusMessage = $"Không tải được yêu cầu hợp tác: {exception.Message}";
        }
        finally
        {
            _isLoading = false;
            OnPropertyChanged(nameof(DataNotice));
        }
    }

    private async Task DecideRequestAsync(object? parameter, string status)
    {
        if (!CanManageRequests)
        {
            StatusMessage = "Bạn chưa được cấp quyền xử lý lời mời và yêu cầu doanh nghiệp.";
            return;
        }
        if (parameter is not CompanyCollaborationRequest request)
            throw new ArgumentException("Yêu cầu cần cập nhật không hợp lệ.", nameof(parameter));
        if (request.Status != CompanyCollaborationRequestStatus.Pending)
        {
            StatusMessage = "Chỉ có thể xử lý lời mời hoặc yêu cầu đang chờ.";
            return;
        }

        try
        {
            await _api.DecideAsync(_companyId, request.Id, status);
            var index = Requests.IndexOf(request);
            if (index < 0)
                throw new InvalidOperationException($"Không tìm thấy yêu cầu {request.Id}.");

            var updatedRequest = request with
            {
                Status = ParseStatus(status)
            };
            Requests[index] = updatedRequest;
            SelectedRequest = updatedRequest;
            StatusMessage = status == "Accepted"
                ? $"Đã chấp nhận “{request.Title}” trên máy chủ."
                : $"Đã từ chối “{request.Title}” trên máy chủ.";
        }
        catch (Exception exception) when (IsApiFailure(exception))
        {
            StatusMessage = $"Không thể cập nhật yêu cầu hợp tác trên máy chủ: {exception.Message}";
        }
    }

    private static CompanyCollaborationRequest Map(
        CompanyCollaborationApiService.CompanyCollaborationResponse request)
    {
        var type = request.Type switch
        {
            "ProjectInvitation" => CompanyCollaborationRequestType.ProjectInvitation,
            "ExternalRequest" => CompanyCollaborationRequestType.ExternalRequest,
            _ => throw new InvalidOperationException($"Loại yêu cầu hợp tác không được hỗ trợ: {request.Type}")
        };
        var projectName = request.ProjectId is { } projectId
            ? $"Dự án {projectId.ToString("N")[..8]}"
            : "Chưa gắn dự án";
        return new CompanyCollaborationRequest(
            request.Id,
            type,
            request.Title,
            request.SenderCompanyName,
            projectName,
            request.Description,
            request.CreatedAtUtc.ToLocalTime().ToString("dd/MM/yyyy"),
            ParseStatus(request.Status));
    }

    private static CompanyCollaborationRequestStatus ParseStatus(string status) => status switch
    {
        "Pending" => CompanyCollaborationRequestStatus.Pending,
        "Accepted" => CompanyCollaborationRequestStatus.Accepted,
        "Rejected" => CompanyCollaborationRequestStatus.Rejected,
        _ => throw new InvalidOperationException($"Trạng thái yêu cầu hợp tác không được hỗ trợ: {status}")
    };

    private static bool IsApiFailure(Exception exception) =>
        exception is TaskMindApiException or HttpRequestException or TaskCanceledException or
            InvalidOperationException or ArgumentException;
}
