using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Net.Http;
using System.Text;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyConversationsViewModel : ViewModelBase
{
    private static readonly CompanyConversationTargetType EmployeeTarget =
        new("Nhân sự", "Nhân sự trong công ty");
    private static readonly CompanyConversationTargetType CandidateTarget =
        new("Ứng viên", "Ứng viên tuyển dụng");

    private readonly MessagingApiService _messaging = new();
    private readonly HashSet<Guid> _sentMessageIds = [];
    private readonly ConversationMessageViewCollection _selectedMessages;
    private Conversation? _selectedConversation;
    private string _newConversationName = string.Empty;
    private string _newConversationContext = string.Empty;
    private string _selectedTargetType = EmployeeTarget.Key;
    private string _messageText = string.Empty;
    private string _dialogMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isCreateDialogOpen;
    private bool _isMembersPanelOpen;
    private bool _isLoading;
    private Task? _initializationTask;

    public CompanyConversationsViewModel()
    {
        Conversations = [];
        _selectedMessages = new ConversationMessageViewCollection(Guid.Empty);
        _selectedMessages.SetSource(_selectedConversation);
        TargetTypes = [EmployeeTarget, CandidateTarget];
        ParticipantOptions = [];
        CreateConversationCommand = new RelayCommand(_ => OpenCreateDialog());
        ConfirmCreateConversationCommand = new AsyncRelayCommand(ConfirmCreateConversationAsync);
        CloseCreateDialogCommand = new RelayCommand(_ => CloseCreateDialog());
        ToggleMembersPanelCommand = new RelayCommand(_ => IsMembersPanelOpen = !IsMembersPanelOpen);
        SendMessageCommand = new AsyncRelayCommand(SendMessageAsync, () => HasMessageText && SelectedConversation is not null);
        SelectMentionCommand = new RelayCommand(SelectMention);
        _isLoading = true;
        StatusMessage = "Đang tải hội thoại từ máy chủ…";
    }

    public ObservableCollection<Conversation> Conversations { get; }
    public ObservableCollection<CompanyConversationTargetType> TargetTypes { get; }
    public ObservableCollection<ConversationParticipantOption> ParticipantOptions { get; }
    public IEnumerable<ConversationParticipantOption> FilteredParticipantOptions =>
        ParticipantOptions.Where(option =>
            option.Member.Type == SelectedTargetType).ToArray();
    public ObservableCollection<ConversationMember> MentionSuggestions { get; } = [];
    public ObservableCollection<ConversationMessageView> SelectedMessages => _selectedMessages;
    public bool HasMessages => SelectedConversation?.Messages.Count > 0;
    public bool HasNoMessages => !HasMessages;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool HasMentionSuggestions => MentionSuggestions.Count > 0;
    public bool HasMessageText => !string.IsNullOrWhiteSpace(MessageText);
    public bool IsCandidateTarget => SelectedTargetType == CandidateTarget.Key;
    public bool IsEmployeeTarget => SelectedTargetType == EmployeeTarget.Key;
    public bool IsDirectConversation => SelectedConversation?.IsDirectConversation == true;
    public int SelectedMemberCount => SelectedConversation?.Members.Count ?? 0;

    public Conversation? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            var previous = _selectedConversation;
            if (SetProperty(ref _selectedConversation, value))
            {
                if (previous is not null)
                    previous.Messages.CollectionChanged -= OnSelectedMessagesChanged;
                if (value is not null)
                    value.Messages.CollectionChanged += OnSelectedMessagesChanged;
                _selectedMessages.SetSource(value);
                OnPropertyChanged(nameof(HasMessages));
                OnPropertyChanged(nameof(HasNoMessages));
                OnPropertyChanged(nameof(IsDirectConversation));
                OnPropertyChanged(nameof(SelectedMemberCount));
                RefreshMentionSuggestions();
            }
        }
    }

    public string SelectedTargetType
    {
        get => _selectedTargetType;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (!SetProperty(ref _selectedTargetType, value))
                return;

            foreach (var option in ParticipantOptions)
                option.IsSelected = false;
            DialogMessage = value == CandidateTarget.Key
                ? "API hiện chỉ hỗ trợ tạo nhóm theo Account ID; hội thoại trực tiếp với ứng viên chưa được hỗ trợ."
                : string.Empty;
            OnPropertyChanged(nameof(IsCandidateTarget));
            OnPropertyChanged(nameof(IsEmployeeTarget));
            OnPropertyChanged(nameof(FilteredParticipantOptions));
        }
    }

    public string NewConversationName
    {
        get => _newConversationName;
        set => SetProperty(ref _newConversationName, value);
    }

    public string MessageText
    {
        get => _messageText;
        set
        {
            if (SetProperty(ref _messageText, value))
            {
                OnPropertyChanged(nameof(HasMessageText));
                RefreshMentionSuggestions();
            }
        }
    }

    public string NewConversationContext
    {
        get => _newConversationContext;
        set => SetProperty(ref _newConversationContext, value);
    }

    public string DialogMessage
    {
        get => _dialogMessage;
        private set => SetProperty(ref _dialogMessage, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
            {
                OnPropertyChanged(nameof(HasStatusMessage));
                OnPropertyChanged(nameof(DataNotice));
            }
        }
    }

    public bool IsCreateDialogOpen
    {
        get => _isCreateDialogOpen;
        private set => SetProperty(ref _isCreateDialogOpen, value);
    }

    public bool IsMembersPanelOpen
    {
        get => _isMembersPanelOpen;
        private set => SetProperty(ref _isMembersPanelOpen, value);
    }

    public RelayCommand CreateConversationCommand { get; }
    public AsyncRelayCommand ConfirmCreateConversationCommand { get; }
    public RelayCommand CloseCreateDialogCommand { get; }
    public RelayCommand ToggleMembersPanelCommand { get; }
    public AsyncRelayCommand SendMessageCommand { get; }
    public RelayCommand SelectMentionCommand { get; }
    public string DataNotice => _isLoading
        ? "ĐANG TẢI HỘI THOẠI TỪ MÁY CHỦ"
        : "HỘI THOẠI ĐƯỢC ĐỒNG BỘ TỪ MÁY CHỦ";

    public Task InitializeAsync() =>
        _initializationTask ??= LoadConversationsAsync();

    public Task LoadSelectedConversationAsync() =>
        !_isLoading && SelectedConversation is { } selected
            ? LoadMessagesAsync(selected)
            : Task.CompletedTask;

    private void OnSelectedMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasMessages));
        OnPropertyChanged(nameof(HasNoMessages));
    }

    private void OpenCreateDialog()
    {
        NewConversationName = string.Empty;
        NewConversationContext = string.Empty;
        SelectedTargetType = EmployeeTarget.Key;
        foreach (var option in ParticipantOptions)
            option.IsSelected = false;
        DialogMessage = string.Empty;
        IsCreateDialogOpen = true;
    }

    private async Task LoadConversationsAsync()
    {
        _isLoading = true;
        OnPropertyChanged(nameof(DataNotice));
        try
        {
            var groups = await _messaging.ListChatGroupsAsync();
            Conversations.Clear();
            var members = new Dictionary<Guid, ConversationMember>();
            foreach (var group in groups)
            {
                var conversationMembers = group.MemberAccountIds
                    .Select(id => new ConversationMember(
                        id, MessagingApiService.AccountLabel(id), "Tài khoản", EmployeeTarget.Key))
                    .ToArray();
                foreach (var member in conversationMembers)
                    members.TryAdd(member.Id, member);
                Conversations.Add(new Conversation(
                    group.Id,
                    MessagingApiService.GroupLabel(group.Id),
                    $"{group.MemberAccountIds.Count} thành viên · {group.CreatedAtUtc.ToLocalTime():dd/MM/yyyy}",
                    Array.Empty<ConversationMessage>(),
                    conversationMembers));
            }

            ParticipantOptions.Clear();
            foreach (var member in members.Values)
                ParticipantOptions.Add(new(member, OnParticipantSelectionChanged));
            SelectedConversation = Conversations.FirstOrDefault();
            StatusMessage = groups.Count == 0 ? "Máy chủ chưa có hội thoại." : string.Empty;
            if (SelectedConversation is { } selected)
                await LoadMessagesAsync(selected);
        }
        catch (Exception exception) when (IsExpectedMessagingException(exception))
        {
            StatusMessage = $"Không tải được hội thoại: {exception.Message}";
        }
        finally
        {
            _isLoading = false;
            OnPropertyChanged(nameof(DataNotice));
        }
    }

    private async Task LoadMessagesAsync(Conversation conversation)
    {
        try
        {
            var group = await _messaging.GetChatGroupAsync(conversation.Id);
            conversation.Members.Clear();
            foreach (var id in group.MemberAccountIds)
                conversation.Members.Add(new ConversationMember(
                    id, MessagingApiService.AccountLabel(id), "Tài khoản", EmployeeTarget.Key));
            var messages = await _messaging.ListChatMessagesAsync(conversation.Id);
            conversation.Messages.Clear();
            foreach (var message in messages)
            {
                conversation.AddMessage(new ConversationMessage(
                    _sentMessageIds.Contains(message.Id) ? Guid.Empty : message.SenderAccountId,
                    MessagingApiService.AccountLabel(message.SenderAccountId),
                    message.Content ?? "[Tin nhắn đã được thu hồi]",
                    MessagingApiService.TimeLabel(message.SentAtUtc)));
            }
            StatusMessage = string.Empty;
        }
        catch (Exception exception) when (IsExpectedMessagingException(exception))
        {
            StatusMessage = $"Không tải được tin nhắn: {exception.Message}";
        }
    }

    private async Task ConfirmCreateConversationAsync()
    {
        var selectedMembers = ParticipantOptions
            .Where(option => option.IsSelected)
            .Select(option => option.Member)
            .ToArray();
        if (IsCandidateTarget)
        {
            DialogMessage = "API hiện không hỗ trợ phân loại ứng viên hoặc tạo hội thoại trực tiếp.";
            return;
        }
        if (selectedMembers.Length == 0)
        {
            DialogMessage = "Vui lòng chọn ít nhất một thành viên có trong các hội thoại hiện tại.";
            return;
        }

        if (IsEmployeeTarget && string.IsNullOrWhiteSpace(NewConversationName))
        {
            DialogMessage = "Vui lòng nhập tên nhóm hội thoại.";
            return;
        }

        try
        {
            var groupId = await _messaging.CreateChatGroupAsync(selectedMembers.Select(member => member.Id));
            CloseCreateDialog();
            await LoadConversationsAsync();
            SelectedConversation = Conversations.FirstOrDefault(group => group.Id == groupId);
            if (SelectedConversation is { } selected)
                await LoadMessagesAsync(selected);
            StatusMessage = $"Đã tạo nhóm trên máy chủ ({MessagingApiService.GroupLabel(groupId)}). API chưa lưu tên hoặc nội dung nhóm.";
        }
        catch (Exception exception) when (IsExpectedMessagingException(exception))
        {
            DialogMessage = $"Không tạo được hội thoại: {exception.Message}";
        }
    }

    private void CloseCreateDialog()
    {
        IsCreateDialogOpen = false;
        DialogMessage = string.Empty;
    }

    private void OnParticipantSelectionChanged(ConversationParticipantOption changedOption)
    {
        if (changedOption.IsSelected && changedOption.Member.Type == CandidateTarget.Key)
        {
            foreach (var option in ParticipantOptions.Where(option =>
                         option.Member.Type == CandidateTarget.Key &&
                         option != changedOption &&
                         option.IsSelected))
                option.IsSelected = false;
        }
        DialogMessage = string.Empty;
    }

    private void RefreshMentionSuggestions()
    {
        MentionSuggestions.Clear();
        var atIndex = MessageText.LastIndexOf('@');
        if (atIndex < 0 || SelectedConversation is null)
        {
            OnPropertyChanged(nameof(HasMentionSuggestions));
            return;
        }

        var query = MessageText[(atIndex + 1)..];
        foreach (var member in SelectedConversation.Members.Where(member =>
                     member.Name.Contains(query, StringComparison.OrdinalIgnoreCase)))
            MentionSuggestions.Add(member);
        OnPropertyChanged(nameof(HasMentionSuggestions));
    }

    private void SelectMention(object? parameter)
    {
        if (parameter is not ConversationMember member)
            throw new ArgumentException("Thành viên cần nhắc tên không hợp lệ.", nameof(parameter));
        if (SelectedConversation is not { } conversation ||
            !conversation.Members.Any(item => item.Id == member.Id))
            throw new InvalidOperationException("Chỉ có thể nhắc tên thành viên của hội thoại hiện tại.");

        var atIndex = MessageText.LastIndexOf('@');
        if (atIndex < 0)
            return;

        MessageText = $"{MessageText[..atIndex]}@{member.Name} ";
    }

    private async Task SendMessageAsync()
    {
        if (SelectedConversation is not { } conversation || string.IsNullOrWhiteSpace(MessageText))
            return;

        var content = MessageText.Trim();
        try
        {
            var messageId = await _messaging.SendMessageAsync(conversation.Id, content);
            _sentMessageIds.Add(messageId);
            MessageText = string.Empty;
            await LoadMessagesAsync(conversation);
            if (string.IsNullOrWhiteSpace(StatusMessage))
                StatusMessage = "Tin nhắn đã được gửi.";
        }
        catch (Exception exception) when (IsExpectedMessagingException(exception))
        {
            StatusMessage = $"Không gửi được tin nhắn: {exception.Message}";
        }
    }

    private static bool IsExpectedMessagingException(Exception exception) =>
        exception is TaskMindApiException or HttpRequestException or TaskCanceledException or
            TimeoutException or InvalidOperationException;
}

