using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Admins;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminAccountRequestsViewModel : ViewModelBase
{
    private readonly AdminAccountWorkspace _workspace;
    private AccountRequestStatusFilter _selectedStatusFilter;
    private AdminAccountRequest? _selectedRequest;
    private AdminAccountRequestStatus _pendingDecision;
    private string _decisionReason = string.Empty;
    private string _decisionMessage = string.Empty;
    private bool _isDecisionDialogOpen;
    private string _dataNotice = "Đang tải kháng nghị tài khoản từ máy chủ…";

    public AdminAccountRequestsViewModel(AdminAccountWorkspace workspace)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        Requests.Clear();
        _selectedStatusFilter = StatusFilters[0];
        _workspace.Requests.CollectionChanged += (_, _) => RefreshRequests();

        ApproveRequestCommand = new RelayCommand(
            parameter => BeginDecision(parameter, AdminAccountRequestStatus.Approved));
        RejectRequestCommand = new RelayCommand(
            parameter => BeginDecision(parameter, AdminAccountRequestStatus.Rejected));
        ConfirmDecisionCommand = new RelayCommand(_ => ConfirmDecision());
        CloseDecisionDialogCommand = new RelayCommand(_ => IsDecisionDialogOpen = false);
        _ = LoadRequestsAsync();
    }

    public ObservableCollection<AdminAccountRequest> Requests => _workspace.Requests;

    public ObservableCollection<AccountRequestStatusFilter> StatusFilters { get; } =
    [
        new(null, "Mọi trạng thái"),
        new(AdminAccountRequestStatus.Pending, "Chờ xử lý"),
        new(AdminAccountRequestStatus.Approved, "Đã chấp nhận"),
        new(AdminAccountRequestStatus.Rejected, "Đã từ chối")
    ];

    public IEnumerable<AdminAccountRequest> FilteredRequests =>
        Requests
            .Where(request => SelectedStatusFilter.Status is null ||
                              request.Status == SelectedStatusFilter.Status)
            .OrderBy(request => request.Status == AdminAccountRequestStatus.Pending ? 0 : 1)
            .ThenByDescending(request => request.SubmittedAtUtc)
            .ToArray();

    public bool HasNoFilteredRequests => !FilteredRequests.Any();

    public int PendingCount =>
        Requests.Count(request => request.Status == AdminAccountRequestStatus.Pending);

    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }

    public string WorkflowExplanation =>
        "Kháng nghị tạo kênh để chủ tài khoản đề nghị rà soát nếu cho rằng quyết định tạm khóa/cấm là nhầm. Đây không phải báo cáo vi phạm; báo cáo thuộc quy trình kiểm duyệt riêng.";

    public AccountRequestStatusFilter SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (SetProperty(ref _selectedStatusFilter, value))
            {
                OnPropertyChanged(nameof(FilteredRequests));
                OnPropertyChanged(nameof(HasNoFilteredRequests));
            }
        }
    }

    public AdminAccountRequest? SelectedRequest
    {
        get => _selectedRequest;
        private set => SetProperty(ref _selectedRequest, value);
    }

    public AdminAccountRequestStatus PendingDecision
    {
        get => _pendingDecision;
        private set
        {
            if (SetProperty(ref _pendingDecision, value))
                OnPropertyChanged(nameof(DecisionTitle));
        }
    }

    public string DecisionTitle =>
        PendingDecision == AdminAccountRequestStatus.Approved
            ? "Chấp nhận kháng nghị"
            : "Từ chối kháng nghị";

    public string DecisionReason
    {
        get => _decisionReason;
        set => SetProperty(ref _decisionReason, value);
    }

    public string DecisionMessage
    {
        get => _decisionMessage;
        private set => SetProperty(ref _decisionMessage, value);
    }

    public bool IsDecisionDialogOpen
    {
        get => _isDecisionDialogOpen;
        set
        {
            if (SetProperty(ref _isDecisionDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public bool IsAnyDialogOpen => IsDecisionDialogOpen;

    public RelayCommand ApproveRequestCommand { get; }
    public RelayCommand RejectRequestCommand { get; }
    public RelayCommand ConfirmDecisionCommand { get; }
    public RelayCommand CloseDecisionDialogCommand { get; }

    private void RefreshRequests()
    {
        OnPropertyChanged(nameof(FilteredRequests));
        OnPropertyChanged(nameof(HasNoFilteredRequests));
        OnPropertyChanged(nameof(PendingCount));
    }

    private void BeginDecision(object? parameter, AdminAccountRequestStatus decision)
    {
        if (parameter is not AdminAccountRequest request)
            throw new ArgumentException("Yêu cầu cần xử lý không hợp lệ.", nameof(parameter));
        if (request.Status != AdminAccountRequestStatus.Pending)
        {
            DecisionMessage = "Kháng nghị này đã được xử lý.";
            return;
        }

        SelectedRequest = request;
        PendingDecision = decision;
        DecisionReason = string.Empty;
        DecisionMessage = string.Empty;
        IsDecisionDialogOpen = true;
    }

    private async void ConfirmDecision()
    {
        if (SelectedRequest is null)
            throw new InvalidOperationException("Chưa chọn kháng nghị cần xử lý.");

        var reason = DecisionReason.Trim();
        if (reason.Length == 0)
        {
            DecisionMessage = "Vui lòng ghi lý do xử lý để lưu vào nhật ký kiểm toán.";
            return;
        }

        if (reason.Length > 500)
        {
            DecisionMessage = "Lý do không được vượt quá 500 ký tự.";
            return;
        }

        var request = Requests.FirstOrDefault(item => item.Id == SelectedRequest.Id);
        if (request is null || request.Status != AdminAccountRequestStatus.Pending)
        {
            DecisionMessage = "Kháng nghị không còn ở trạng thái chờ xử lý.";
            return;
        }

        try
        {
            await AdminApiSupport.PostDataAsync<AdminApiSupport.OperationResult>(
                $"admin/account-appeals/{request.Id}/decision",
                new
                {
                    Decision = PendingDecision == AdminAccountRequestStatus.Approved ? "Accepted" : "Rejected",
                    Reason = reason
                });
            await LoadRequestsAsync();
            await LoadAccountsAsync();
            SelectedRequest = Requests.FirstOrDefault(item => item.Id == request.Id);
            IsDecisionDialogOpen = false;
            DataNotice = "Kháng nghị và quyết định được đọc/ghi qua API.";
        }
        catch (Exception exception)
        {
            DecisionMessage = $"Không thể xử lý kháng nghị: {exception.Message}";
        }
    }

    private async Task LoadRequestsAsync()
    {
        try
        {
            var page = await AdminApiSupport.GetDataAsync<AdminApiSupport.Page<AdminApiSupport.AccountAppealDto>>(
                "admin/account-appeals?page=1&pageSize=100");
            Requests.Clear();
            foreach (var appeal in page.Items)
            {
                var status = appeal.Status.Equals("Accepted", StringComparison.OrdinalIgnoreCase)
                    ? AdminAccountRequestStatus.Approved
                    : Enum.TryParse<AdminAccountRequestStatus>(appeal.Status, true, out var parsedStatus)
                        ? parsedStatus
                        : AdminAccountRequestStatus.Pending;
                var role = Enum.TryParse<AdminAccountRole>(appeal.SubjectAccountRole, true, out var parsedRole)
                    ? parsedRole
                    : AdminAccountRole.User;
                var accountStatus = Enum.TryParse<AdminAccountStatus>(
                    appeal.AccountStatusAtSubmission, true, out var parsedAccountStatus)
                    ? parsedAccountStatus
                    : (AdminAccountStatus?)null;
                Requests.Add(new AdminAccountRequest(
                    appeal.Id,
                    new AccountRequestSubmitter(
                        appeal.RequesterAccountId, appeal.RequesterDisplayName, appeal.RequesterEmail),
                    appeal.SubjectAccountId,
                    appeal.SubjectAccountName,
                    appeal.SubjectAccountEmail,
                    role,
                    appeal.Reason,
                    appeal.SubmittedAtUtc.UtcDateTime,
                    status,
                    appeal.DecisionReason)
                {
                    AccountStatusAtSubmission = accountStatus,
                    DecisionAtUtc = appeal.DecidedAtUtc?.UtcDateTime
                });
            }
            DataNotice = $"Đã tải {Requests.Count} kháng nghị từ API.";
        }
        catch (Exception exception)
        {
            Requests.Clear();
            DataNotice = $"Không thể tải kháng nghị từ API: {exception.Message}";
        }
    }

    private async Task LoadAccountsAsync()
    {
        try
        {
            var page = await AdminApiSupport.GetDataAsync<AdminApiSupport.Page<AdminApiSupport.AdminAccountDto>>(
                "admin/accounts?page=1&pageSize=100");
            _workspace.Accounts.Clear();
            foreach (var account in page.Items)
            {
                var role = Enum.TryParse<AdminAccountRole>(account.Role, true, out var parsedRole)
                    ? parsedRole
                    : AdminAccountRole.User;
                var status = Enum.TryParse<AdminAccountStatus>(account.Status, true, out var parsedStatus)
                    ? parsedStatus
                    : AdminAccountStatus.Active;
                _workspace.Accounts.Add(new AdminAccountRecord(
                    account.Id, account.DisplayName, account.Email, role, status,
                    false, DateTime.MinValue, null, null, null));
            }
        }
        catch (Exception exception)
        {
            DataNotice += $" Danh sách tài khoản chưa được làm mới: {exception.Message}";
        }
    }
}
