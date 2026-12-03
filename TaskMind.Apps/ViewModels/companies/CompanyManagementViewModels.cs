using System.Collections.ObjectModel;
using System.Globalization;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public abstract class CompanyManagementViewModel : ViewModelBase
{
    private CompanyManagementRecord _selectedRecord;
    private CompanyManagementAction? _pendingAction;
    private string _actionReason = string.Empty;
    private string _newRecordTitle = string.Empty;
    private string _newRecordFormat = "Phỏng vấn trực tuyến";
    private string _newRecordLocation = string.Empty;
    private string _newRecordDescription = string.Empty;
    private string _newSalaryType = "Mức cố định";
    private string _newSalaryAmount = string.Empty;
    private string _newSalaryMinimum = string.Empty;
    private string _newSalaryMaximum = string.Empty;
    private string _dialogMessage = string.Empty;
    private string _statusMessage = string.Empty;
    private bool _isActionDialogOpen;
    private bool _isCreateDialogOpen;

    protected CompanyManagementViewModel(
        string title,
        string description,
        IEnumerable<CompanyManagementRecord> records,
        bool canCreateNew = false)
    {
        Title = title;
        Description = description;
        Records = new ObservableCollection<CompanyManagementRecord>(records);
        if (Records.Count == 0)
            throw new ArgumentException("Danh sách quản lý phải có ít nhất một bản ghi.", nameof(records));

        _selectedRecord = Records[0];
        CanCreateNew = canCreateNew;
        RequestActionCommand = new RelayCommand(RequestAction);
        ConfirmActionCommand = new RelayCommand(_ => ConfirmAction());
        CreateNewCommand = new RelayCommand(_ => OpenCreateDialog());
        ConfirmCreateCommand = new RelayCommand(_ => ConfirmCreate());
        CloseDialogCommand = new RelayCommand(_ => CloseDialog());
    }

    public string Title { get; }
    public string Description { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · CHƯA KẾT NỐI API";
    public ObservableCollection<CompanyManagementRecord> Records { get; }
    public bool CanCreateNew { get; }
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool HasNoAvailableActions => AvailableActions.Count == 0;
    public bool IsRecruitmentLocationVisible => NewRecordFormat != "Phỏng vấn trực tuyến";
    public ObservableCollection<string> RecruitmentFormats { get; } =
    [
        "Phỏng vấn trực tuyến",
        "Phỏng vấn trực tiếp"
    ];
    public ObservableCollection<string> RecruitmentSalaryTypes { get; } =
    [
        "Mức cố định",
        "Khoảng lương"
    ];
    public bool IsFixedSalary => NewSalaryType == RecruitmentSalaryTypes[0];
    public bool IsSalaryRange => NewSalaryType == RecruitmentSalaryTypes[1];
    public bool IsAnyDialogOpen => IsActionDialogOpen || IsCreateDialogOpen;
    public IReadOnlyList<CompanyManagementAction> AvailableActions => SelectedRecord.Actions;

    public CompanyManagementRecord SelectedRecord
    {
        get => _selectedRecord;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (!SetProperty(ref _selectedRecord, value))
                return;

            OnPropertyChanged(nameof(AvailableActions));
            OnPropertyChanged(nameof(HasNoAvailableActions));
        }
    }

    public string ActionReason
    {
        get => _actionReason;
        set => SetProperty(ref _actionReason, value);
    }

    public string NewRecordTitle
    {
        get => _newRecordTitle;
        set => SetProperty(ref _newRecordTitle, value);
    }

    public string NewRecordFormat
    {
        get => _newRecordFormat;
        set
        {
            if (SetProperty(ref _newRecordFormat, value))
            {
                if (!IsRecruitmentLocationVisible)
                    NewRecordLocation = string.Empty;
                OnPropertyChanged(nameof(IsRecruitmentLocationVisible));
            }
        }
    }

    public string NewRecordLocation
    {
        get => _newRecordLocation;
        set => SetProperty(ref _newRecordLocation, value);
    }

    public string NewRecordDescription
    {
        get => _newRecordDescription;
        set => SetProperty(ref _newRecordDescription, value);
    }

    public string NewSalaryType
    {
        get => _newSalaryType;
        set
        {
            if (SetProperty(ref _newSalaryType, value))
            {
                OnPropertyChanged(nameof(IsFixedSalary));
                OnPropertyChanged(nameof(IsSalaryRange));
            }
        }
    }

    public string NewSalaryAmount
    {
        get => _newSalaryAmount;
        set => SetProperty(ref _newSalaryAmount, value);
    }

    public string NewSalaryMinimum
    {
        get => _newSalaryMinimum;
        set => SetProperty(ref _newSalaryMinimum, value);
    }

    public string NewSalaryMaximum
    {
        get => _newSalaryMaximum;
        set => SetProperty(ref _newSalaryMaximum, value);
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

    public string PendingActionLabel => _pendingAction?.Label ?? string.Empty;
    public string PendingConfirmationText => _pendingAction?.ConfirmationText ?? string.Empty;
    public bool IsPendingReasonRequired => _pendingAction?.RequiresReason == true;

    public bool IsActionDialogOpen
    {
        get => _isActionDialogOpen;
        private set
        {
            if (SetProperty(ref _isActionDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public bool IsCreateDialogOpen
    {
        get => _isCreateDialogOpen;
        private set
        {
            if (SetProperty(ref _isCreateDialogOpen, value))
                OnPropertyChanged(nameof(IsAnyDialogOpen));
        }
    }

    public RelayCommand RequestActionCommand { get; }
    public RelayCommand ConfirmActionCommand { get; }
    public RelayCommand CreateNewCommand { get; }
    public RelayCommand ConfirmCreateCommand { get; }
    public RelayCommand CloseDialogCommand { get; }

    protected abstract CompanyManagementRecord ApplyAction(
        CompanyManagementRecord record,
        CompanyManagementAction action,
        string reason);

    protected virtual CompanyManagementRecord CreateRecord() =>
        throw new InvalidOperationException($"{Title} không hỗ trợ tạo bản ghi mới.");

    protected virtual string? ValidateNewRecord() => null;

    private void RequestAction(object? parameter)
    {
        if (parameter is not CompanyManagementAction action)
            throw new ArgumentException("Thao tác quản trị không hợp lệ.", nameof(parameter));

        if (!AvailableActions.Any(item => item.Key == action.Key))
        {
            DialogMessage = "Thao tác này hiện không khả dụng.";
            return;
        }

        _pendingAction = action;
        ActionReason = string.Empty;
        DialogMessage = string.Empty;
        OnPropertyChanged(nameof(PendingActionLabel));
        OnPropertyChanged(nameof(PendingConfirmationText));
        OnPropertyChanged(nameof(IsPendingReasonRequired));
        IsActionDialogOpen = true;
    }

    private void ConfirmAction()
    {
        var action = _pendingAction ??
                     throw new InvalidOperationException("Chưa chọn thao tác quản trị.");
        var reason = ActionReason.Trim();
        if (action.RequiresReason && reason.Length == 0)
        {
            DialogMessage = "Vui lòng nhập lý do thực hiện thao tác.";
            return;
        }
        if (!AvailableActions.Any(item => item.Key == action.Key))
        {
            DialogMessage = "Thao tác này hiện không khả dụng.";
            return;
        }

        var updatedRecord = ApplyAction(SelectedRecord, action, reason);
        ReplaceSelectedRecord(updatedRecord);
        StatusMessage = $"Đã cập nhật “{updatedRecord.Title}” trong bản xem trước.";
        CloseDialog();
    }

    private void OpenCreateDialog()
    {
        if (!CanCreateNew)
            return;

        NewRecordTitle = string.Empty;
        NewRecordFormat = RecruitmentFormats[0];
        NewRecordLocation = string.Empty;
        NewRecordDescription = string.Empty;
        NewSalaryType = RecruitmentSalaryTypes[0];
        NewSalaryAmount = string.Empty;
        NewSalaryMinimum = string.Empty;
        NewSalaryMaximum = string.Empty;
        DialogMessage = string.Empty;
        IsCreateDialogOpen = true;
    }

    private void ConfirmCreate()
    {
        if (!CanCreateNew)
            return;
        if (string.IsNullOrWhiteSpace(NewRecordTitle))
        {
            DialogMessage = "Vui lòng nhập tiêu đề.";
            return;
        }
        var validationMessage = ValidateNewRecord();
        if (validationMessage is not null)
        {
            DialogMessage = validationMessage;
            return;
        }

        var record = CreateRecord();
        Records.Insert(0, record);
        SelectedRecord = record;
        StatusMessage = $"Đã tạo “{record.Title}” trong bản xem trước.";
        CloseDialog();
    }

    private void ReplaceSelectedRecord(CompanyManagementRecord updatedRecord)
    {
        var index = Records.IndexOf(SelectedRecord);
        if (index < 0)
            throw new InvalidOperationException($"Không tìm thấy bản ghi {SelectedRecord.Id}.");

        Records[index] = updatedRecord;
        SelectedRecord = updatedRecord;
    }

    private void CloseDialog()
    {
        IsActionDialogOpen = false;
        IsCreateDialogOpen = false;
        _pendingAction = null;
        ActionReason = string.Empty;
        DialogMessage = string.Empty;
        OnPropertyChanged(nameof(PendingActionLabel));
        OnPropertyChanged(nameof(PendingConfirmationText));
        OnPropertyChanged(nameof(IsPendingReasonRequired));
    }
}

public sealed class CompanyStaffViewModel : CompanyManagementViewModel
{
    public CompanyStaffViewModel() : base(
        "Nhân sự",
        "Xem hồ sơ thành viên và quản lý trạng thái nhân sự trong doanh nghiệp.",
        [
            new("STAFF-001", "Nguyễn Hoàng Yến", "Quản lý dự án · yen.nguyen@saomai.vn",
                "Đang hoạt động", "Thành viên phụ trách điều phối các dự án nội bộ.",
                "Y",
                [new("Vai trò", "Quản lý dự án"), new("Email", "yen.nguyen@saomai.vn"), new("Ngày tham gia", "12/04/2025")],
                [new("Deactivate", "Ngừng hoạt động", "Ngừng hoạt động tài khoản nhân sự này?", true)]),
            new("STAFF-002", "Lê Minh Khang", "Kỹ sư phần mềm · khang.le@saomai.vn",
                "Đang hoạt động", "Thành viên nhóm phát triển nền tảng học tập số.",
                "K",
                [new("Vai trò", "Kỹ sư phần mềm"), new("Email", "khang.le@saomai.vn"), new("Ngày tham gia", "03/06/2025")],
                [new("Deactivate", "Ngừng hoạt động", "Ngừng hoạt động tài khoản nhân sự này?", true)]),
            new("STAFF-003", "Phạm Quốc Bảo", "Thiết kế sản phẩm · bao.pham@saomai.vn",
                "Đã ngừng hoạt động", "Thành viên phụ trách thiết kế trải nghiệm sản phẩm.",
                "B",
                [new("Vai trò", "Thiết kế sản phẩm"), new("Email", "bao.pham@saomai.vn"), new("Ngày tham gia", "19/08/2025")],
                [])
        ])
    {
    }

    protected override CompanyManagementRecord ApplyAction(
        CompanyManagementRecord record,
        CompanyManagementAction action,
        string reason)
    {
        if (action.Key != "Deactivate" || record.Status != "Đang hoạt động")
            throw new InvalidOperationException("Không thể ngừng hoạt động nhân sự này.");

        return record with
        {
            Status = "Đã ngừng hoạt động",
            Actions = []
        };
    }
}

public sealed class CompanyRecruitmentViewModel : CompanyManagementViewModel
{
    private static readonly CompanyManagementAction Publish =
        new("Publish", "Đăng tin", "Đăng tin tuyển dụng này?", false);
    private static readonly CompanyManagementAction Close =
        new("Close", "Đóng tin", "Đóng tin tuyển dụng này?", false);
    private static readonly CompanyManagementAction Cancel =
        new("Cancel", "Hủy tin", "Hủy tin tuyển dụng này?", true);

    public CompanyRecruitmentViewModel() : base(
        "Tuyển dụng",
        "Quản lý tin tuyển dụng, xem thông tin vị trí và điều chỉnh trạng thái đăng tin.",
        [
            CreatePosting("JOB-001", "Product Designer", "Toàn thời gian · TP. Hồ Chí Minh",
                "Đang mở", "Tìm kiếm Product Designer tham gia nhóm sản phẩm số.",
                "12 hồ sơ · Đăng 20/11/2026", [new("Cấp độ", "Middle"), new("Địa điểm", "TP. Hồ Chí Minh"), new("Hồ sơ ứng tuyển", "12")],
                [Close, Cancel], new(20_000_000m, null)),
            CreatePosting("JOB-002", "Backend Developer", "Toàn thời gian · Làm việc kết hợp",
                "Đang mở", "Phát triển dịch vụ nền tảng và API cho các sản phẩm doanh nghiệp.",
                "8 hồ sơ · Đăng 25/11/2026", [new("Cấp độ", "Junior/Middle"), new("Địa điểm", "Làm việc kết hợp"), new("Hồ sơ ứng tuyển", "8")],
                [Close, Cancel], new(18_000_000m, 28_000_000m)),
            CreatePosting("JOB-003", "Chuyên viên kiểm thử", "Toàn thời gian · Hà Nội",
                "Bản nháp", "Tham gia xây dựng kế hoạch kiểm thử chất lượng sản phẩm.",
                "Cập nhật 30/11/2026", [new("Cấp độ", "Junior"), new("Địa điểm", "Hà Nội"), new("Hồ sơ ứng tuyển", "0")],
                [Publish, Cancel], new(12_000_000m, 16_000_000m)),
            CreatePosting("JOB-004", "Thực tập sinh Marketing", "Thực tập · TP. Hồ Chí Minh",
                "Đã đóng", "Hỗ trợ triển khai nội dung truyền thông và chiến dịch marketing.",
                "Đã nhận 24 hồ sơ", [new("Cấp độ", "Thực tập"), new("Mức lương", "Thỏa thuận"), new("Địa điểm", "TP. Hồ Chí Minh"), new("Hồ sơ ứng tuyển", "24")],
                [])
        ],
        canCreateNew: true)
    {
    }

    protected override CompanyManagementRecord ApplyAction(
        CompanyManagementRecord record,
        CompanyManagementAction action,
        string reason)
    {
        return action.Key switch
        {
            "Publish" when record.Status == "Bản nháp" =>
                record with { Status = "Đang mở", Actions = [Close, Cancel] },
            "Close" when record.Status == "Đang mở" =>
                record with { Status = "Đã đóng", Actions = [] },
            "Cancel" when record.Status is "Bản nháp" or "Đang mở" =>
                record with { Status = "Đã hủy", Actions = [] },
            _ => throw new InvalidOperationException("Không thể thực hiện thao tác với tin tuyển dụng này.")
        };
    }

    protected override CompanyManagementRecord CreateRecord()
    {
        var title = NewRecordTitle.Trim();
        var format = NewRecordFormat;
        var location = NewRecordLocation.Trim();
        var subtitle = format == RecruitmentFormats[0]
            ? format
            : $"{format} · {location}";
        var description = NewRecordDescription.Trim();
        var salary = BuildSalary();
        var details = new List<CompanyManagementDetail>
        {
            new("Hình thức phỏng vấn", format)
        };
        if (IsRecruitmentLocationVisible)
            details.Add(new("Địa điểm", location));
        details.Add(new("Hồ sơ ứng tuyển", "0"));

        return CreatePosting(
            $"JOB-{Records.Count + 1:000}",
            title,
            subtitle,
            "Bản nháp",
            description,
            "Vừa tạo trong bản xem trước",
            details,
            [Publish, Cancel],
            salary);
    }

    protected override string? ValidateNewRecord()
    {
        if (IsRecruitmentLocationVisible && string.IsNullOrWhiteSpace(NewRecordLocation))
            return "Vui lòng nhập địa điểm phỏng vấn.";

        if (IsFixedSalary)
            return TryParseSalary(NewSalaryAmount, out _)
                ? null
                : "Vui lòng nhập mức lương cố định hợp lệ bằng số VNĐ.";

        if (!IsSalaryRange ||
            !TryParseSalary(NewSalaryMinimum, out var minimum) ||
            !TryParseSalary(NewSalaryMaximum, out var maximum) ||
            maximum <= minimum)
            return "Vui lòng nhập khoảng lương hợp lệ; mức tối đa phải lớn hơn mức tối thiểu.";

        return null;
    }

    private CompanyRecruitmentSalary BuildSalary()
    {
        if (IsFixedSalary)
        {
            TryParseSalary(NewSalaryAmount, out var amount);
            return new(amount, null);
        }

        TryParseSalary(NewSalaryMinimum, out var minimum);
        TryParseSalary(NewSalaryMaximum, out var maximum);
        return new(minimum, maximum);
    }

    private static bool TryParseSalary(string value, out decimal amount)
    {
        return (decimal.TryParse(value, NumberStyles.Number, CultureInfo.CurrentCulture, out amount) ||
                decimal.TryParse(value, NumberStyles.Number, CultureInfo.GetCultureInfo("vi-VN"), out amount)) &&
               amount > 0 &&
               amount == decimal.Truncate(amount);
    }

    private static CompanyManagementRecord CreatePosting(
        string id,
        string title,
        string subtitle,
        string status,
        string description,
        string metadata,
        IReadOnlyList<CompanyManagementDetail> details,
        IReadOnlyList<CompanyManagementAction> actions,
        CompanyRecruitmentSalary? salary = null)
    {
        var recordDetails = new List<CompanyManagementDetail>(details);
        if (salary is not null)
            recordDetails.Add(new("Mức lương", salary.Label));
        recordDetails.Add(new("Cập nhật", metadata));
        return new(id, title, subtitle, status, description, "T", recordDetails, actions, salary);
    }
}

public sealed class CompanyContractsViewModel : CompanyManagementViewModel
{
    private static readonly CompanyManagementAction Activate =
        new("Activate", "Kích hoạt", "Kích hoạt hợp đồng này?", false);
    private static readonly CompanyManagementAction Complete =
        new("Complete", "Hoàn thành", "Xác nhận hoàn thành hợp đồng này?", false);
    private static readonly CompanyManagementAction Dispute =
        new("Dispute", "Mở tranh chấp", "Mở tranh chấp cho hợp đồng này?", true);
    private static readonly CompanyManagementAction Cancel =
        new("Cancel", "Hủy hợp đồng", "Hủy hợp đồng này?", true);

    public CompanyContractsViewModel() : base(
        "Hợp đồng",
        "Xem thông tin hợp đồng trao đổi và quản lý các thao tác khả dụng.",
        [
            CreateContract("CON-001", "Hợp đồng GreenTech", "GreenTech · Đối tác: Sao Mai",
                "Đang thương lượng", "Phát triển và triển khai mô-đun quản lý năng lượng.",
                [new("Bên A", "Sao Mai"), new("Bên B", "Đối tác GreenTech"), new("Giá trị", "120.000.000 VND"), new("Thanh toán", "Theo cột mốc")],
                [Activate, Dispute, Cancel]),
            CreateContract("CON-002", "Hợp đồng nền tảng học tập", "Giai đoạn 2 · Đối tác: EduNext",
                "Đang thực hiện", "Mở rộng nền tảng học tập và triển khai các tính năng giai đoạn 2.",
                [new("Bên A", "Sao Mai"), new("Bên B", "EduNext"), new("Giá trị", "85.000.000 VND"), new("Thanh toán", "Trọn gói")],
                [Complete, Dispute, Cancel]),
            CreateContract("CON-003", "Hợp đồng tư vấn sản phẩm", "Tư vấn trải nghiệm người dùng",
                "Đã hoàn thành", "Tư vấn và đánh giá trải nghiệm sản phẩm doanh nghiệp.",
                [new("Bên A", "Sao Mai"), new("Bên B", "Design Lab"), new("Giá trị", "24.000.000 VND"), new("Thanh toán", "Trọn gói")],
                [])
        ])
    {
    }

    protected override CompanyManagementRecord ApplyAction(
        CompanyManagementRecord record,
        CompanyManagementAction action,
        string reason)
    {
        return action.Key switch
        {
            "Activate" when record.Status == "Đang thương lượng" =>
                record with { Status = "Đang thực hiện", Actions = [Complete, Dispute, Cancel] },
            "Complete" when record.Status == "Đang thực hiện" =>
                record with { Status = "Đã hoàn thành", Actions = [] },
            "Dispute" when record.Status is "Đang thương lượng" or "Đang thực hiện" =>
                record with { Status = "Đang tranh chấp", Actions = [] },
            "Cancel" when record.Status is "Đang thương lượng" or "Đang thực hiện" =>
                record with { Status = "Đã hủy", Actions = [] },
            _ => throw new InvalidOperationException("Không thể thực hiện thao tác với hợp đồng này.")
        };
    }

    private static CompanyManagementRecord CreateContract(
        string id,
        string title,
        string subtitle,
        string status,
        string description,
        IReadOnlyList<CompanyManagementDetail> details,
        IReadOnlyList<CompanyManagementAction> actions) =>
        new(id, title, subtitle, status, description, "H", details, actions);
}

public sealed class CompanyAppointmentsViewModel : CompanyManagementViewModel
{
    private static readonly CompanyManagementAction Complete =
        new("Complete", "Đánh dấu hoàn thành", "Đánh dấu lịch hẹn đã hoàn thành?", false);
    private static readonly CompanyManagementAction Cancel =
        new("Cancel", "Hủy lịch hẹn", "Hủy lịch hẹn này?", true);

    public CompanyAppointmentsViewModel() : base(
        "Lịch hẹn",
        "Xem thông tin buổi hẹn và quản lý trạng thái lịch làm việc của doanh nghiệp.",
        [
            CreateAppointment("APT-001", "Rà soát tiến độ GreenTech", "Dự án · GreenTech",
                "Sắp diễn ra", "Cập nhật tiến độ, rà soát rủi ro và thống nhất các đầu việc tiếp theo.",
                [new("Thời gian", "02/12/2026 · 09:00 - 09:45"), new("Địa điểm", "Phòng họp Sao Mai · Tầng 5"), new("Người tham dự", "Nguyễn Hoàng Yến, Trần Minh Phúc, Đặng Gia Hân")],
                [Complete, Cancel]),
            CreateAppointment("APT-002", "Phỏng vấn Product Designer", "Tuyển dụng · Product Designer",
                "Sắp diễn ra", "Phỏng vấn vòng chuyên môn với ứng viên cho vị trí Product Designer.",
                [new("Thời gian", "02/12/2026 · 14:00 - 14:45"), new("Địa điểm", "Họp trực tuyến"), new("Người tham dự", "Đặng Gia Hân, Phạm Quốc Bảo")],
                [Complete, Cancel]),
            CreateAppointment("APT-003", "Trao đổi giai đoạn 2", "Dự án · Nền tảng học tập số",
                "Đã xác nhận", "Thống nhất phạm vi công việc và kế hoạch triển khai giai đoạn 2.",
                [new("Thời gian", "03/12/2026 · 10:30 - 11:15"), new("Địa điểm", "Phòng họp Sao Mai · Tầng 3"), new("Người tham dự", "Nguyễn Hoàng Yến, Lê Minh Khang, Võ Ngọc Mai")],
                [Complete, Cancel]),
            CreateAppointment("APT-004", "Họp nhóm quản lý tuần", "Nội bộ · Quản lý",
                "Đã xác nhận", "Tổng hợp hoạt động tuần và kế hoạch ưu tiên cho tuần tiếp theo.",
                [new("Thời gian", "04/12/2026 · 15:00 - 16:00"), new("Địa điểm", "Phòng họp trực tuyến"), new("Người tham dự", "Nguyễn Hoàng Yến, Lê Minh Khang, Đặng Gia Hân")],
                [Complete, Cancel])
        ])
    {
    }

    protected override CompanyManagementRecord ApplyAction(
        CompanyManagementRecord record,
        CompanyManagementAction action,
        string reason)
    {
        return action.Key switch
        {
            "Complete" when record.Status is "Sắp diễn ra" or "Đã xác nhận" =>
                record with { Status = "Đã hoàn thành", Actions = [] },
            "Cancel" when record.Status is "Sắp diễn ra" or "Đã xác nhận" =>
                record with { Status = "Đã hủy", Actions = [] },
            _ => throw new InvalidOperationException("Không thể thực hiện thao tác với lịch hẹn này.")
        };
    }

    private static CompanyManagementRecord CreateAppointment(
        string id,
        string title,
        string subtitle,
        string status,
        string description,
        IReadOnlyList<CompanyManagementDetail> details,
        IReadOnlyList<CompanyManagementAction> actions) =>
        new(id, title, subtitle, status, description, "L", details, actions);
}

public sealed class CompanyInterviewsViewModel : CompanyManagementViewModel
{
    private static readonly CompanyManagementAction Confirm =
        new("Confirm", "Xác nhận lịch", "Xác nhận lịch phỏng vấn này?", false);
    private static readonly CompanyManagementAction Complete =
        new("Complete", "Hoàn tất phỏng vấn", "Đánh dấu buổi phỏng vấn đã hoàn tất?", false);
    private static readonly CompanyManagementAction Cancel =
        new("Cancel", "Hủy lịch", "Hủy lịch phỏng vấn này?", true);

    public CompanyInterviewsViewModel() : base(
        "Phỏng vấn",
        "Theo dõi lịch, ứng viên và kết quả các buổi phỏng vấn tuyển dụng.",
        [
            CreateInterview("INT-001", "Nguyễn Minh Anh", "Product Designer · Vòng chuyên môn",
                "Chờ xác nhận", "Trao đổi kinh nghiệm thiết kế sản phẩm và giải quyết bài toán trải nghiệm.",
                [new("Thời gian", "02/12/2026 · 14:00"), new("Hình thức", "Trực tuyến"), new("Người phỏng vấn", "Phạm Quốc Bảo"), new("Tin tuyển dụng", "Product Designer")],
                [Confirm, Cancel]),
            CreateInterview("INT-002", "Trần Quốc Huy", "Backend Developer · Vòng kỹ thuật",
                "Đã xác nhận", "Đánh giá kiến thức backend, thiết kế API và xử lý dữ liệu.",
                [new("Thời gian", "03/12/2026 · 09:30"), new("Hình thức", "Trực tiếp · Phòng họp tầng 3"), new("Người phỏng vấn", "Lê Minh Khang"), new("Tin tuyển dụng", "Backend Developer")],
                [Complete, Cancel]),
            CreateInterview("INT-003", "Lê Thu Hà", "Product Designer · Vòng làm quen",
                "Đã hoàn thành", "Ứng viên đã hoàn tất buổi trao đổi ban đầu.",
                [new("Thời gian", "30/11/2026 · 10:00"), new("Hình thức", "Trực tuyến"), new("Người phỏng vấn", "Đặng Gia Hân"), new("Kết quả", "Chờ cập nhật")],
                [])
        ])
    {
    }

    protected override CompanyManagementRecord ApplyAction(
        CompanyManagementRecord record,
        CompanyManagementAction action,
        string reason)
    {
        return action.Key switch
        {
            "Confirm" when record.Status == "Chờ xác nhận" =>
                record with { Status = "Đã xác nhận", Actions = [Complete, Cancel] },
            "Complete" when record.Status == "Đã xác nhận" =>
                record with { Status = "Đã hoàn thành", Actions = [] },
            "Cancel" when record.Status is "Chờ xác nhận" or "Đã xác nhận" =>
                record with { Status = "Đã hủy", Actions = [] },
            _ => throw new InvalidOperationException("Không thể thực hiện thao tác với lịch phỏng vấn này.")
        };
    }

    private static CompanyManagementRecord CreateInterview(
        string id,
        string title,
        string subtitle,
        string status,
        string description,
        IReadOnlyList<CompanyManagementDetail> details,
        IReadOnlyList<CompanyManagementAction> actions) =>
        new(id, title, subtitle, status, description, "P", details, actions);
}
