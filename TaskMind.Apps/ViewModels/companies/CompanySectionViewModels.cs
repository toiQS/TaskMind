using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using Microsoft.Win32;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyOverviewViewModel : ViewModelBase
{
    public CompanyOverviewViewModel()
    {
        Metrics =
        [
            new("Dự án đang chạy", "12", "3 dự án gần hoàn thành", "D"),
            new("Thành viên", "34", "Đội ngũ doanh nghiệp", "N"),
            new("Tin tuyển dụng", "5", "2 tin đang mở", "T"),
            new("Hợp đồng", "8", "1 cần theo dõi", "H")
        ];
        Activities =
        [
            new("Ứng viên mới", "Product Designer · 4 hồ sơ ứng tuyển", "Mới", "18 phút trước"),
            new("Cập nhật dự án", "Nền tảng học tập · Có bản cập nhật mới", "Đang chạy", "45 phút trước"),
            new("Hợp đồng trao đổi", "Dự án GreenTech · Chờ xác nhận", "Cần xử lý", "2 giờ trước")
        ];
    }

    public ObservableCollection<CompanyDashboardMetric> Metrics { get; }
    public ObservableCollection<CompanyActivity> Activities { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
}

public sealed class CompanyReportsViewModel : ViewModelBase
{
    private string _statusMessage = string.Empty;

    public CompanyReportsViewModel()
    {
        Rows =
        [
            new("Dự án", 12, 8, 2, 2),
            new("Nhân sự", 34, 30, 0, 4),
            new("Tuyển dụng", 5, 3, 0, 2),
            new("Phỏng vấn", 3, 1, 1, 1),
            new("Hợp đồng", 8, 3, 2, 1),
            new("Lịch hẹn", 4, 2, 1, 1)
        ];
        ExportCommand = new RelayCommand(_ => Export());
    }

    public ObservableCollection<CompanyReportRow> Rows { get; }
    public int CategoryCount => Rows.Count;
    public int TotalRecords => Rows.Sum(row => row.Total);
    public int NeedsAttentionCount => Rows.Sum(row => row.NeedsAttention);
    public string ReportPeriod => DateTime.Now.ToString("MM/yyyy");
    public string ReportPeriodLabel => $"Kỳ báo cáo: {ReportPeriod}";
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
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
    public RelayCommand ExportCommand { get; }

    private void Export()
    {
        var dialog = new SaveFileDialog
        {
            Title = "Xuất báo cáo doanh nghiệp",
            Filter = "CSV UTF-8 (*.csv)|*.csv",
            FileName = $"BaoCaoDoanhNghiep_{DateTime.Now:yyyyMMdd}.csv",
            DefaultExt = ".csv",
            AddExtension = true
        };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            File.WriteAllText(dialog.FileName, BuildCsv(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            StatusMessage = $"Đã xuất báo cáo ra tệp: {dialog.FileName}";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            StatusMessage = $"Không thể xuất báo cáo: {exception.Message}";
        }
    }

    private string BuildCsv()
    {
        var csv = new StringBuilder();
        csv.AppendLine("Danh mục,Tổng số,Đang xử lý,Hoàn thành,Cần chú ý");
        foreach (var row in Rows)
        {
            csv.Append(CsvField(row.Category)).Append(',')
                .Append(row.Total).Append(',')
                .Append(row.InProgress).Append(',')
                .Append(row.Completed).Append(',')
                .Append(row.NeedsAttention).AppendLine();
        }

        return csv.ToString();
    }

    private static string CsvField(string value) => $"\"{value.Replace("\"", "\"\"")}\"";
}

public sealed class CompanyConversationsViewModel : ViewModelBase
{
    private static readonly CompanyConversationTargetType EmployeeTarget =
        new("Nhân sự", "Nhân sự trong công ty");
    private static readonly CompanyConversationTargetType CandidateTarget =
        new("Ứng viên", "Ứng viên tuyển dụng");
    private static readonly CompanyConversationMember CurrentUser =
        new("current-user", "Bạn", "Quản trị viên", EmployeeTarget.Key);

    private CompanyConversation? _selectedConversation;
    private string _newConversationName = string.Empty;
    private string _newConversationContext = string.Empty;
    private string _selectedTargetType = EmployeeTarget.Key;
    private string _messageText = string.Empty;
    private string _dialogMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isCreateDialogOpen;
    private bool _isMembersPanelOpen;

    public CompanyConversationsViewModel()
    {
        Conversations =
        [
            new("CHAT-001", "Nhóm dự án GreenTech", "Dự án · GreenTech",
                "Mình đã kiểm tra và gửi lại kết quả.", "10:42", 2,
                [
                    new("Phạm Quốc Bảo", "Bản kiểm thử đã sẵn sàng.", "10:10", false),
                    new("Bạn", "Mình sẽ xem lại trong buổi sáng.", "10:18", true),
                    new("Võ Ngọc Mai", "Mình đã kiểm tra và gửi lại kết quả.", "10:42", false)
                ],
                [
                    CurrentUser,
                    new("staff-bao", "Phạm Quốc Bảo", "Thiết kế sản phẩm", "Nhân sự"),
                    new("staff-mai", "Võ Ngọc Mai", "Kỹ sư phần mềm", "Nhân sự"),
                    new("staff-khang", "Lê Minh Khang", "Quản lý dự án", "Nhân sự")
                ]),
            new("CHAT-002", "Trao đổi tuyển dụng", "Tuyển dụng · Product Designer",
                "Ứng viên đã xác nhận lịch phỏng vấn.", "Hôm qua", 0,
                [
                    new("Đặng Gia Hân", "Có 4 hồ sơ mới cho vị trí Product Designer.", "Hôm qua", false),
                    new("Bạn", "Ứng viên đã xác nhận lịch phỏng vấn.", "Hôm qua", true)
                ],
                [
                    CurrentUser,
                    new("staff-han", "Đặng Gia Hân", "Chuyên viên tuyển dụng", "Nhân sự"),
                    new("candidate-minh-anh", "Nguyễn Minh Anh", "Ứng viên · Product Designer", "Ứng viên", "Chờ phỏng vấn")
                ]),
            new("CHAT-003", "Nhóm quản lý nội bộ", "Doanh nghiệp · Nội bộ",
                "Cuộc họp tuần bắt đầu lúc 14:00.", "Thứ 2", 0,
                [
                    new("Nguyễn Hoàng Yến", "Mọi người cập nhật tiến độ trước cuộc họp nhé.", "Thứ 2", false),
                    new("Bạn", "Cuộc họp tuần bắt đầu lúc 14:00.", "Thứ 2", true)
                ],
                [
                    CurrentUser,
                    new("staff-yen", "Nguyễn Hoàng Yến", "Quản lý dự án", "Nhân sự"),
                    new("staff-khang", "Lê Minh Khang", "Kỹ sư phần mềm", "Nhân sự"),
                    new("staff-han", "Đặng Gia Hân", "Chuyên viên tuyển dụng", "Nhân sự")
                ])
        ];
        _selectedConversation = Conversations[0];
        TargetTypes = [EmployeeTarget, CandidateTarget];
        ParticipantOptions =
        [
            new(new("staff-yen", "Nguyễn Hoàng Yến", "Quản lý dự án", "Nhân sự"), OnParticipantSelectionChanged),
            new(new("staff-khang", "Lê Minh Khang", "Kỹ sư phần mềm", "Nhân sự"), OnParticipantSelectionChanged),
            new(new("staff-bao", "Phạm Quốc Bảo", "Thiết kế sản phẩm", "Nhân sự"), OnParticipantSelectionChanged),
            new(new("staff-mai", "Võ Ngọc Mai", "Kỹ sư phần mềm", "Nhân sự"), OnParticipantSelectionChanged),
            new(new("staff-han", "Đặng Gia Hân", "Chuyên viên tuyển dụng", "Nhân sự"), OnParticipantSelectionChanged),
            new(new("candidate-minh-anh", "Nguyễn Minh Anh", "Product Designer", "Ứng viên", "Chờ phỏng vấn"), OnParticipantSelectionChanged),
            new(new("candidate-quoc-huy", "Trần Quốc Huy", "Backend Developer", "Ứng viên", "Đang phỏng vấn"), OnParticipantSelectionChanged),
            new(new("candidate-thu-ha", "Lê Thu Hà", "Product Designer", "Ứng viên", "Đã hoàn thành"), OnParticipantSelectionChanged)
        ];
        CreateConversationCommand = new RelayCommand(_ => OpenCreateDialog());
        ConfirmCreateConversationCommand = new RelayCommand(_ => ConfirmCreateConversation());
        CloseCreateDialogCommand = new RelayCommand(_ => CloseCreateDialog());
        ToggleMembersPanelCommand = new RelayCommand(_ => IsMembersPanelOpen = !IsMembersPanelOpen);
        SendMessageCommand = new RelayCommand(_ => SendMessage());
        SelectMentionCommand = new RelayCommand(SelectMention);
    }

    public ObservableCollection<CompanyConversation> Conversations { get; }
    public ObservableCollection<CompanyConversationTargetType> TargetTypes { get; }
    public ObservableCollection<ConversationParticipantOption> ParticipantOptions { get; }
    public IEnumerable<ConversationParticipantOption> FilteredParticipantOptions =>
        ParticipantOptions.Where(option =>
            option.Member.Type == SelectedTargetType &&
            (SelectedTargetType != CandidateTarget.Key || IsEligibleCandidate(option.Member))).ToArray();
    public ObservableCollection<CompanyConversationMember> MentionSuggestions { get; } = [];
    public bool HasMessages => SelectedConversation?.Messages.Count > 0;
    public bool HasNoMessages => !HasMessages;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool HasMentionSuggestions => MentionSuggestions.Count > 0;
    public bool HasMessageText => !string.IsNullOrWhiteSpace(MessageText);
    public bool IsCandidateTarget => SelectedTargetType == CandidateTarget.Key;
    public bool IsEmployeeTarget => SelectedTargetType == EmployeeTarget.Key;
    public bool IsDirectConversation => SelectedConversation?.IsDirectConversation == true;
    public int SelectedMemberCount => SelectedConversation?.Members.Count ?? 0;

    public CompanyConversation? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            if (SetProperty(ref _selectedConversation, value))
            {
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
            DialogMessage = string.Empty;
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
                OnPropertyChanged(nameof(HasStatusMessage));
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
    public RelayCommand ConfirmCreateConversationCommand { get; }
    public RelayCommand CloseCreateDialogCommand { get; }
    public RelayCommand ToggleMembersPanelCommand { get; }
    public RelayCommand SendMessageCommand { get; }
    public RelayCommand SelectMentionCommand { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";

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

    private void ConfirmCreateConversation()
    {
        var selectedMembers = ParticipantOptions
            .Where(option => option.IsSelected)
            .Select(option => option.Member)
            .ToArray();
        if (selectedMembers.Length == 0)
        {
            DialogMessage = SelectedTargetType == CandidateTarget.Key
                ? "Vui lòng chọn ứng viên để tạo hội thoại trực tiếp."
                : "Vui lòng chọn ít nhất một nhân sự để thêm vào hội thoại.";
            return;
        }

        if (IsCandidateTarget && selectedMembers.Length != 1)
        {
            DialogMessage = "Chỉ có thể chọn một ứng viên để tạo hội thoại trực tiếp.";
            return;
        }

        if (IsCandidateTarget && !IsEligibleCandidate(selectedMembers[0]))
        {
            DialogMessage = "Chỉ có thể tạo hội thoại trực tiếp với ứng viên đang chờ hoặc đang phỏng vấn.";
            return;
        }

        if (IsEmployeeTarget && string.IsNullOrWhiteSpace(NewConversationName))
        {
            DialogMessage = "Vui lòng nhập tên nhóm hội thoại.";
            return;
        }

        var isDirect = IsCandidateTarget;
        var name = isDirect ? selectedMembers[0].Name : NewConversationName.Trim();
        var context = isDirect
            ? $"Ứng viên · {selectedMembers[0].Role}"
            : string.IsNullOrWhiteSpace(NewConversationContext)
                ? "Doanh nghiệp · Nội bộ"
                : NewConversationContext.Trim();
        var conversation = new CompanyConversation(
            $"CHAT-{Conversations.Count + 1:000}",
            name,
            context,
            "Chưa có tin nhắn",
            "Vừa tạo",
            0,
            Array.Empty<CompanyConversationMessage>(),
            [CurrentUser, .. selectedMembers],
            isDirect);
        Conversations.Insert(0, conversation);
        SelectedConversation = conversation;
        StatusMessage = isDirect
            ? $"Đã tạo hội thoại trực tiếp với ứng viên {name} trong bản xem trước."
            : $"Đã tạo nhóm “{name}” với {selectedMembers.Length} nhân sự trong bản xem trước.";
        CloseCreateDialog();
    }

    private void CloseCreateDialog()
    {
        IsCreateDialogOpen = false;
        DialogMessage = string.Empty;
    }

    private static bool IsEligibleCandidate(CompanyConversationMember member) =>
        member.InterviewStatus is "Chờ phỏng vấn" or "Đang phỏng vấn";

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
        if (parameter is not CompanyConversationMember member)
            throw new ArgumentException("Thành viên cần nhắc tên không hợp lệ.", nameof(parameter));
        if (SelectedConversation is not { } conversation ||
            !conversation.Members.Any(item => item.Id == member.Id))
            throw new InvalidOperationException("Chỉ có thể nhắc tên thành viên của hội thoại hiện tại.");

        var atIndex = MessageText.LastIndexOf('@');
        if (atIndex < 0)
            return;

        MessageText = $"{MessageText[..atIndex]}@{member.Name} ";
    }

    private void SendMessage()
    {
        if (SelectedConversation is not { } conversation)
            return;

        var content = MessageText.Trim();
        if (content.Length == 0)
            return;

        var message = new CompanyConversationMessage("Bạn", content, DateTime.Now.ToString("HH:mm"), true);
        var updatedConversation = conversation with
        {
            LastMessage = content,
            LastMessageTime = message.Time,
            Messages = [.. conversation.Messages, message]
        };
        var index = Conversations.IndexOf(conversation);
        if (index < 0)
            throw new InvalidOperationException($"Không tìm thấy hội thoại {conversation.Id}.");

        Conversations[index] = updatedConversation;
        SelectedConversation = updatedConversation;
        MessageText = string.Empty;
    }
}

public sealed record CompanyConversationTargetType(string Key, string Label);

public sealed class ConversationParticipantOption : ViewModelBase
{
    private bool _isSelected;
    private readonly Action<ConversationParticipantOption> _selectionChanged;

    public ConversationParticipantOption(
        CompanyConversationMember member,
        Action<ConversationParticipantOption> selectionChanged)
    {
        Member = member;
        _selectionChanged = selectionChanged;
    }

    public CompanyConversationMember Member { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetProperty(ref _isSelected, value))
                _selectionChanged(this);
        }
    }
}
