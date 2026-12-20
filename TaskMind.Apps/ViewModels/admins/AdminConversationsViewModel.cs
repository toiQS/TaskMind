using System.Collections.ObjectModel;
using TaskMind.Apps.Models.Admins;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminConversationsViewModel : ViewModelBase
{
    private string _searchText = string.Empty;
    private AdminConversationStatusFilter _selectedStatusFilter;
    private AdminConversation? _selectedConversation;
    private string _selectedAction = string.Empty;
    private string _actionReason = string.Empty;
    private string _actionMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isActionDialogOpen;
    private string _dataNotice = "Đang tải hội thoại từ máy chủ…";

    public AdminConversationsViewModel()
    {
        Conversations = [];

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
        _ = LoadConversationsAsync();
    }

    public ObservableCollection<AdminConversation> Conversations { get; }
    public ObservableCollection<AdminConversationStatusFilter> StatusFilters { get; }
    public ObservableCollection<AdminConversationAuditEntry> AuditEntries { get; }
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }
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
                                      conversation.Id.ToString().Contains(search, StringComparison.OrdinalIgnoreCase) ||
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

    private async void ConfirmAction()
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

        try
        {
            var conversationId = SelectedConversation.Id;
            var action = SelectedAction;
            var route = action switch
            {
                "Truy cập nhóm" => $"admin/conversations/{conversationId}/access-requests",
                "Thu hồi toàn bộ tin nhắn" => $"admin/conversations/{conversationId}/message-withdrawals",
                "Xóa nhóm" => $"admin/conversations/{conversationId}/deletion",
                _ => throw new InvalidOperationException("Thao tác hội thoại không được hỗ trợ.")
            };
            await AdminApiSupport.PostDataAsync<AdminApiSupport.OperationResult>(
                route, new { Decision = action, Reason = reason });
            await LoadConversationsAsync();
            SelectedConversation = Conversations.FirstOrDefault(item => item.Id == conversationId);
            StatusMessage = $"Đã gửi thao tác “{action}” qua API cho hội thoại.";
            CloseActionDialog();
        }
        catch (Exception exception)
        {
            ActionMessage = $"Không thể xử lý hội thoại qua API: {exception.Message}";
        }
    }

    private async Task LoadConversationsAsync()
    {
        try
        {
            var page = await AdminApiSupport.GetDataAsync<AdminApiSupport.Page<AdminApiSupport.AdminChatGroupDto>>(
                "admin/conversations?page=1&pageSize=100");
            Conversations.Clear();
            foreach (var group in page.Items)
            {
                var participants = group.Participants.Select(participant => participant.DisplayName).ToArray();
                Conversations.Add(new AdminConversation(
                    group.Id,
                    participants.Length == 0 ? $"Hội thoại {group.Id}" : string.Join(", ", participants.Take(3)),
                    string.Join(" · ", group.Participants.Select(participant => participant.Role).Distinct()),
                    group.CreatedAtUtc,
                    participants,
                    Array.Empty<AdminConversationMessage>(),
                    group.Status));
            }
            DataNotice =
                $"Đã tải {Conversations.Count} hội thoại từ API. API không trả tin nhắn hoặc nhật ký gắn với từng hội thoại.";
            RefreshConversations();
        }
        catch (Exception exception)
        {
            Conversations.Clear();
            DataNotice = $"Không thể tải hội thoại từ API: {exception.Message}";
        }
    }
}
