using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyStaffViewModel : CompanyManagementViewModel
{
    private readonly Guid _companyId;
    private readonly ICompanyStaffApiService _api;
    private bool _isLoaded;

    public CompanyStaffViewModel(Guid companyId, ICompanyStaffApiService? api = null)
        : base(
            "Nhân sự",
            "Xem thành viên, cập nhật quyền tuyển dụng và quản lý trạng thái nhân sự.",
            [CreateEmptyRecord()])
    {
        if (companyId == Guid.Empty)
            throw new ArgumentException("Mã công ty không hợp lệ.", nameof(companyId));
        _companyId = companyId;
        _api = api ?? CompanyStaffApiService.Shared;
    }

    public override string DataNotice => "DỮ LIỆU TỪ TASKMIND API";

    public async Task LoadAsync()
    {
        if (_isLoaded)
            return;

        try
        {
            var staff = await _api.ListStaffAsync(_companyId);
            Records.Clear();
            foreach (var member in staff)
                Records.Add(ToRecord(member));
            if (Records.Count == 0)
                Records.Add(CreateEmptyRecord());
            SelectedRecord = Records[0];
            _isLoaded = true;
            SetStatusMessage(staff.Count == 0
                ? "Công ty chưa có nhân sự nào."
                : $"Đã tải {staff.Count} nhân sự.");
        }
        catch (TaskMindApiException exception)
        {
            _isLoaded = true;
            SetStatusMessage($"Không thể tải danh sách nhân sự: {exception.Message}");
        }
    }

    protected override CompanyManagementRecord ApplyAction(
        CompanyManagementRecord record,
        CompanyManagementAction action,
        string reason) =>
        throw new InvalidOperationException("Thao tác nhân sự phải được xác nhận qua API.");

    protected override async Task<CompanyManagementRecord?> ApplyActionAsync(
        CompanyManagementRecord record,
        CompanyManagementAction action,
        string reason)
    {
        try
        {
            switch (action.Key)
            {
                case "RecruitmentPermission":
                    var grantPermission = !record.Details.Any(detail =>
                        detail.Label == "Quyền tuyển dụng" && detail.Value == "Đã cấp");
                    await _api.SetRecruitmentPermissionAsync(
                        _companyId, record.Id, grantPermission);
                    return record with
                    {
                        Details = CreateDetails(record, grantPermission),
                        Actions = CreateActions(record.Status == "Đang hoạt động", grantPermission)
                    };
                case "Deactivate":
                    await _api.DeactivateAsync(_companyId, record.Id);
                    return record with
                    {
                        Status = "Đã ngừng hoạt động",
                        Details = CreateDetails(record, canManageRecruitment: false, isActive: false),
                        Actions = []
                    };
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(action), action.Key, "Thao tác quản lý nhân sự không được hỗ trợ.");
            }
        }
        catch (TaskMindApiException exception)
        {
            DialogMessage = $"Không thể cập nhật nhân sự: {exception.Message}";
            return null;
        }
    }

    protected override Task<string> GetActionSuccessMessageAsync(
        CompanyManagementRecord record, CompanyManagementAction action) =>
        Task.FromResult(action.Key switch
        {
            "RecruitmentPermission" => record.Details.Any(detail =>
                detail.Label == "Quyền tuyển dụng" && detail.Value == "Đã cấp")
                ? $"Đã cấp quyền tuyển dụng cho {record.Title}."
                : $"Đã thu hồi quyền tuyển dụng của {record.Title}.",
            "Deactivate" => $"Đã ngừng hoạt động nhân sự {record.Title}.",
            _ => throw new ArgumentOutOfRangeException(
                nameof(action), action.Key, "Thao tác quản lý nhân sự không được hỗ trợ.")
        });

    private static CompanyManagementRecord ToRecord(StaffResponse member)
    {
        var fullName = $"{member.FirstName} {member.LastName}".Trim();
        return new CompanyManagementRecord(
            member.AccountId,
            string.IsNullOrWhiteSpace(member.NickName) ? fullName : member.NickName,
            fullName,
            member.IsActive ? "Đang hoạt động" : "Đã ngừng hoạt động",
            member.IsActive
                ? "Quản lý trạng thái nhân sự và quyền truy cập tuyển dụng."
                : "Tài khoản nhân sự đã ngừng hoạt động.",
            string.IsNullOrEmpty(fullName) ? "N" : fullName[..1].ToUpperInvariant(),
            CreateDetails(member, fullName),
            CreateActions(member.IsActive, member.CanManageRecruitment));
    }

    private static IReadOnlyList<CompanyManagementDetail> CreateDetails(
        StaffResponse member, string fullName) =>
    [
        new("Họ và tên", fullName),
        new("Ngày tham gia", member.CreatedAtUtc.ToLocalTime().ToString("dd/MM/yyyy")),
        new("Quyền tuyển dụng", member.CanManageRecruitment ? "Đã cấp" : "Chưa cấp"),
        new("Trạng thái", member.IsActive ? "Đang hoạt động" : "Đã ngừng hoạt động")
    ];

    private static IReadOnlyList<CompanyManagementDetail> CreateDetails(
        CompanyManagementRecord record, bool canManageRecruitment, bool isActive = true) =>
    [
        new("Họ và tên", record.Subtitle),
        new("Quyền tuyển dụng", canManageRecruitment ? "Đã cấp" : "Chưa cấp"),
        new("Trạng thái", isActive ? "Đang hoạt động" : "Đã ngừng hoạt động")
    ];

    private static IReadOnlyList<CompanyManagementAction> CreateActions(
        bool isActive, bool canManageRecruitment)
    {
        if (!isActive)
            return [];

        var actions = new List<CompanyManagementAction>
        {
            new(
                "RecruitmentPermission",
                canManageRecruitment ? "Thu hồi quyền tuyển dụng" : "Cấp quyền tuyển dụng",
                canManageRecruitment
                    ? "Thu hồi quyền quản trị tuyển dụng của nhân sự này?"
                    : "Cấp quyền quản trị tuyển dụng cho nhân sự này?",
                false)
        };
        actions.Add(new(
            "Deactivate",
            "Ngừng hoạt động",
            "Ngừng hoạt động tài khoản nhân sự này?",
            false));
        return actions;
    }

    private static CompanyManagementRecord CreateEmptyRecord() =>
        new(
            Guid.Empty,
            "Chưa có nhân sự",
            "Danh sách nhân sự sẽ tải từ API.",
            "Chưa có dữ liệu",
            "Chưa có nhân sự nào trong danh sách.",
            "N",
            [],
            []);
}
