using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Admins;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed record AdminConversationStatusFilter(string? Status, string Label);

public sealed class AdminConversationsViewModel : ViewModelBase
{
    private static readonly DateTime NowUtc = DateTime.UtcNow;
    private string _searchText = string.Empty;
    private AdminConversationStatusFilter _selectedStatusFilter;
    private AdminConversation? _selectedConversation;
    private string _selectedAction = string.Empty;
    private string _actionReason = string.Empty;
    private string _actionMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isActionDialogOpen;

    public AdminConversationsViewModel()
    {
        Conversations =
        [
            new("CHAT-001", "Nhóm dự án GreenTech", "Trao đổi · Dự án GreenTech",
                NowUtc.AddDays(-12),
                ["Lê Minh Khang", "Phạm Quốc Bảo", "Võ Ngọc Mai"],
                [
                    new("MSG-001", "Phạm Quốc Bảo", "Bản kiểm thử đã sẵn sàng.", NowUtc.AddMinutes(-42)),
                    new("MSG-002", "Võ Ngọc Mai", "Mình đã kiểm tra và gửi lại kết quả.", NowUtc.AddMinutes(-28)),
                    new("MSG-003", "Lê Minh Khang", "Cảm ơn, đã cập nhật dự án.", NowUtc.AddMinutes(-15))
                ]),
            new("CHAT-002", "Nhóm tổ chức Sao Mai", "Tổ chức · Công ty Sao Mai",
                NowUtc.AddDays(-30),
                ["Nguyễn Hoàng Yến", "Lê Minh Khang", "Phạm Quốc Bảo", "Đỗ Tuấn Anh", "Bùi Thanh Tùng"],
                [
                    new("MSG-004", "Nguyễn Hoàng Yến", "Đã nhận thông báo từ hệ thống.", NowUtc.AddHours(-4)),
                    new("MSG-005", "Phạm Quốc Bảo", "Tôi sẽ theo dõi yêu cầu này.", NowUtc.AddHours(-3))
                ]),
            new("CHAT-003", "Nhóm giảng viên kỹ năng", "Tổ chức · Trường Công nghệ Số",
                NowUtc.AddDays(-8),
                ["Trần Minh Phúc", "Võ Ngọc Mai", "Đặng Gia Hân"],
                [
                    new("MSG-006", "Võ Ngọc Mai", "Lịch học tuần tới đã được cập nhật.", NowUtc.AddDays(-1)),
                    new("MSG-007", "Trần Minh Phúc", "Cảm ơn mọi người.", NowUtc.AddHours(-20), true)
                ]),
            new("CHAT-004", "Nhóm hỗ trợ cũ", "Tổ chức · Trung tâm Kỹ năng Mở",
                NowUtc.AddDays(-90),
                ["Phạm Quốc Bảo", "Đặng Gia Hân"],
                [
                    new("MSG-008", "Phạm Quốc Bảo", "Nhóm hỗ trợ đã kết thúc.", NowUtc.AddDays(-30), true)
                ],
                Status: "Deleted")
        ];

        StatusFilters =
        [
            new(null, "Mọi trạng thái"),
            new("Active", "Đang hoạt động"),
            new("Deleted", "Đã xóa")
        ];
        _selectedStatusFilter = StatusFilters[0];

        AuditEntries = [];
        Conversations.CollectionChanged += (_, _) => RefreshConversations();
        AuditEntries.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(SelectedAuditEntries));
            OnPropertyChanged(nameof(HasSelectedAuditEntries));
        };
        OpenActionCommand = new RelayCommand(OpenAction);
        CloseActionDialogCommand = new RelayCommand(_ => CloseActionDialog());
        ConfirmActionCommand = new RelayCommand(_ => ConfirmAction());
    }

    public ObservableCollection<AdminConversation> Conversations { get; }
    public ObservableCollection<AdminConversationStatusFilter> StatusFilters { get; }
    public ObservableCollection<AdminConversationAuditEntry> AuditEntries { get; }
    public string DataNotice =>
        "DỮ LIỆU MẪU · Chưa kết nối API. Lý do truy cập và thao tác chỉ được ghi trong phiên xem trước.";
    public int ConversationCount => Conversations.Count;
    public int ActiveConversationCount => Conversations.Count(item => item.Status == "Active");
    public int DeletedConversationCount => Conversations.Count(item => item.Status == "Deleted");
    public bool HasNoConversations => !FilteredConversations.Any();
    public bool HasSelectedConversation => SelectedConversation is not null;
    public bool HasNoSelectedConversation => SelectedConversation is null;
    public bool HasAvailableActions => AvailableActions.Count > 0;
    public bool HasSelectedAuditEntries => SelectedAuditEntries.Any();
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool IsAnyDialogOpen => IsActionDialogOpen;
    public IEnumerable<AdminConversationAuditEntry> SelectedAuditEntries =>
        SelectedConversation is null
            ? Array.Empty<AdminConversationAuditEntry>()
            : AuditEntries.Where(entry => entry.ConversationId == SelectedConversation.Id)
                .OrderByDescending(entry => entry.OccurredAtUtc)
                .ToArray();

    public IEnumerable<AdminConversation> FilteredConversations
    {
        get
        {
            var search = SearchText.Trim();
            return Conversations
                .Where(conversation => SelectedStatusFilter.Status is null ||
                                       conversation.Status == SelectedStatusFilter.Status)
                .Where(conversation => search.Length == 0 ||
                                      conversation.Id.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                      conversation.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                      conversation.Scope.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                                      conversation.MemberNames.Any(member =>
                                          member.Contains(search, StringComparison.OrdinalIgnoreCase)))
                .OrderByDescending(conversation =>
                    conversation.Messages.OrderByDescending(message => message.SentAtUtc)
                        .FirstOrDefault()?.SentAtUtc ?? conversation.CreatedAtUtc)
                .ToArray();
        }
    }

    public IReadOnlyList<string> AvailableActions
    {
        get
        {
            var conversation = SelectedConversation;
            if (conversation is null || conversation.Status != "Active")
                return Array.Empty<string>();

            var actions = new List<string>();
            if (!conversation.IsMessagesVisible)
                actions.Add("Truy cập nhóm");
            if (conversation.HasActiveMessages)
                actions.Add("Thu hồi toàn bộ tin nhắn");
            actions.Add("Xóa nhóm");
            return actions;
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                OnPropertyChanged(nameof(FilteredConversations));
                OnPropertyChanged(nameof(HasNoConversations));
            }
        }
    }

    public AdminConversationStatusFilter SelectedStatusFilter
    {
        get => _selectedStatusFilter;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (SetProperty(ref _selectedStatusFilter, value))
            {
                OnPropertyChanged(nameof(FilteredConversations));
                OnPropertyChanged(nameof(HasNoConversations));
            }
        }
    }

    public AdminConversation? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            if (SetProperty(ref _selectedConversation, value))
            {
                OnPropertyChanged(nameof(AvailableActions));
                OnPropertyChanged(nameof(HasAvailableActions));
                OnPropertyChanged(nameof(HasSelectedConversation));
                OnPropertyChanged(nameof(HasNoSelectedConversation));
                OnPropertyChanged(nameof(SelectedAuditEntries));
                OnPropertyChanged(nameof(HasSelectedAuditEntries));
            }
        }
    }

    public string SelectedAction
    {
        get => _selectedAction;
        set => SetProperty(ref _selectedAction, value);
    }

    public string ActionReason
    {
        get => _actionReason;
        set => SetProperty(ref _actionReason, value);
    }

    public string ActionMessage
    {
        get => _actionMessage;
        private set => SetProperty(ref _actionMessage, value);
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

    public bool IsActionDialogOpen
    {
        get => _isActionDialogOpen;
        private set
        {
            if (SetProperty(ref _isActionDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public RelayCommand OpenActionCommand { get; }
    public RelayCommand CloseActionDialogCommand { get; }
    public RelayCommand ConfirmActionCommand { get; }

    private void RefreshConversations()
    {
        OnPropertyChanged(nameof(FilteredConversations));
        OnPropertyChanged(nameof(ConversationCount));
        OnPropertyChanged(nameof(ActiveConversationCount));
        OnPropertyChanged(nameof(DeletedConversationCount));
        OnPropertyChanged(nameof(HasNoConversations));
        OnPropertyChanged(nameof(AvailableActions));
        OnPropertyChanged(nameof(HasAvailableActions));
    }

    private void OpenAction(object? parameter)
    {
        if (parameter is not AdminConversation conversation)
            throw new ArgumentException("Hội thoại cần xử lý không hợp lệ.", nameof(parameter));

        SelectedConversation = conversation;
        SelectedAction = AvailableActions.FirstOrDefault() ?? string.Empty;
        ActionReason = string.Empty;
        ActionMessage = string.Empty;
        IsActionDialogOpen = true;
    }

    private void CloseActionDialog()
    {
        ActionReason = string.Empty;
        ActionMessage = string.Empty;
        IsActionDialogOpen = false;
    }

    private void ConfirmAction()
    {
        if (SelectedConversation is null)
            throw new InvalidOperationException("Chưa chọn hội thoại cần xử lý.");
        if (!AvailableActions.Contains(SelectedAction, StringComparer.Ordinal))
        {
            ActionMessage = "Thao tác đã chọn không còn khả dụng.";
            return;
        }

        var reason = ActionReason.Trim();
        if (reason.Length is < 1 or > 500)
        {
            ActionMessage = "Lý do bắt buộc và không được vượt quá 500 ký tự.";
            return;
        }

        var updatedConversation = SelectedAction switch
        {
            "Truy cập nhóm" => SelectedConversation with
            {
                IsMessagesVisible = true,
                LastAdminActionLabel = "Admin đã truy cập hội thoại",
                LastActionReason = reason
            },
            "Thu hồi toàn bộ tin nhắn" => SelectedConversation with
            {
                Messages = SelectedConversation.Messages
                    .Select(message => message with { IsWithdrawn = true })
                    .ToArray(),
                LastAdminActionLabel = "Admin đã thu hồi toàn bộ tin nhắn",
                LastActionReason = reason
            },
            "Xóa nhóm" => SelectedConversation with
            {
                Status = "Deleted",
                IsMessagesVisible = false,
                LastAdminActionLabel = "Admin đã xóa nhóm",
                LastActionReason = reason
            },
            _ => throw new ArgumentOutOfRangeException(nameof(SelectedAction), SelectedAction,
                "Thao tác hội thoại không được hỗ trợ.")
        };

        var existingConversation = Conversations.FirstOrDefault(item =>
            item.Id == updatedConversation.Id);
        if (existingConversation is null)
            throw new InvalidOperationException($"Không tìm thấy hội thoại {updatedConversation.Id}.");

        Conversations[Conversations.IndexOf(existingConversation)] = updatedConversation;
        SelectedConversation = updatedConversation;
        AuditEntries.Add(new(
            updatedConversation.Id,
            updatedConversation.Name,
            SelectedAction,
            reason,
            DateTime.UtcNow));
        StatusMessage =
            $"Đã cập nhật hội thoại {updatedConversation.Name} trong phiên xem trước; chưa ghi AuditLog máy chủ.";
        CloseActionDialog();
    }
}
