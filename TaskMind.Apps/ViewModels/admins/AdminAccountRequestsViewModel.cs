using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Admins;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed record AccountRequestStatusFilter(AdminAccountRequestStatus? Status, string Label);

public sealed class AdminAccountRequestsViewModel : ViewModelBase
{
    private readonly AdminAccountWorkspace _workspace;
    private AccountRequestStatusFilter _selectedStatusFilter;
    private AdminAccountRequest? _selectedRequest;
    private AdminAccountRequestStatus _pendingDecision;
    private string _decisionReason = string.Empty;
    private string _decisionMessage = string.Empty;
    private bool _isDecisionDialogOpen;

    public AdminAccountRequestsViewModel(AdminAccountWorkspace workspace)
    {
        _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
        _selectedStatusFilter = StatusFilters[0];
        _workspace.Requests.CollectionChanged += (_, _) => RefreshRequests();

        ApproveRequestCommand = new RelayCommand(
            parameter => BeginDecision(parameter, AdminAccountRequestStatus.Approved));
        RejectRequestCommand = new RelayCommand(
            parameter => BeginDecision(parameter, AdminAccountRequestStatus.Rejected));
        ConfirmDecisionCommand = new RelayCommand(_ => ConfirmDecision());
        CloseDecisionDialogCommand = new RelayCommand(_ => IsDecisionDialogOpen = false);
    }

    public ObservableCollection<AdminAccountRequest> Requests => _workspace.Requests;

    public ObservableCollection<AccountRequestStatusFilter> StatusFilters { get; } =
    [
        new(null, "Mọi trạng thái"),
        new(AdminAccountRequestStatus.Pending, "Chờ xử lý"),
        new(AdminAccountRequestStatus.Approved, "Đã duyệt"),
        new(AdminAccountRequestStatus.Rejected, "Từ chối")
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

    public string DataNotice =>
        "DỮ LIỆU MẪU · Chưa có API tiếp nhận hoặc xử lý yêu cầu tài khoản.";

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
            ? "Duyệt yêu cầu"
            : "Từ chối yêu cầu";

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
            DecisionMessage = "Yêu cầu này đã được xử lý.";
            return;
        }

        SelectedRequest = request;
        PendingDecision = decision;
        DecisionReason = string.Empty;
        DecisionMessage = string.Empty;
        IsDecisionDialogOpen = true;
    }

    private void ConfirmDecision()
    {
        if (SelectedRequest is null)
            throw new InvalidOperationException("Chưa chọn yêu cầu cần xử lý.");

        var reason = DecisionReason.Trim();
        if (reason.Length == 0)
        {
            DecisionMessage = "Vui lòng ghi lý do xử lý để làm nội dung audit.";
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
            DecisionMessage = "Yêu cầu không còn ở trạng thái chờ xử lý.";
            return;
        }

        var account = _workspace.FindAccount(request.AccountId);
        if (account is null)
            throw new InvalidOperationException($"Không tìm thấy tài khoản {request.AccountId}.");

        if (PendingDecision == AdminAccountRequestStatus.Approved)
        {
            if (request.Kind == AdminAccountRequestKind.Verification && account.IsVerified)
            {
                DecisionMessage = "Tài khoản đã được xác minh trước đó; yêu cầu cần được rà soát lại.";
                return;
            }

            if (request.Kind == AdminAccountRequestKind.AccessAppeal &&
                account.Status is AdminAccountStatus.Active or AdminAccountStatus.Deleted)
            {
                DecisionMessage = "Trạng thái hiện tại không cho phép duyệt kháng nghị này.";
                return;
            }

            var updatedAccount = request.Kind switch
            {
                AdminAccountRequestKind.Verification => account with
                {
                    IsVerified = true,
                    LastActionReason = reason
                },
                AdminAccountRequestKind.AccessAppeal
                    when account.Status is AdminAccountStatus.Paused or AdminAccountStatus.Blocked =>
                    account with
                    {
                        Status = AdminAccountStatus.Active,
                        LastActionReason = reason
                    },
                _ => throw new ArgumentOutOfRangeException(nameof(request.Kind), request.Kind,
                    "Loại yêu cầu không được hỗ trợ.")
            };
            _workspace.UpdateAccount(updatedAccount);
        }

        _workspace.UpdateRequest(request with
        {
            Status = PendingDecision,
            DecisionReason = reason
        });
        SelectedRequest = request with { Status = PendingDecision, DecisionReason = reason };
        IsDecisionDialogOpen = false;
        RefreshRequests();
    }
}
