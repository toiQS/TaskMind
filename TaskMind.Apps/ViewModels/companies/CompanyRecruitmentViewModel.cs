using System.Net.Http;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyRecruitmentViewModel : CompanyManagementViewModel
{
    private static readonly CompanyManagementAction Publish =
        new("Publish", "Đăng tin", "Đăng tin tuyển dụng này?", false);
    private static readonly CompanyManagementAction Close =
        new("Close", "Đóng tin", "Đóng tin tuyển dụng này?", false);
    private static readonly CompanyManagementAction Cancel =
        new("Cancel", "Hủy tin", "Hủy tin tuyển dụng này?", true);
    private readonly Guid _companyId;
    private readonly IRecruitmentApiService _api;
    private bool _isLoading;
    private bool _isInitialized;
    private Task? _initializationTask;

    public CompanyRecruitmentViewModel(Guid companyId) : this(companyId, RecruitmentApiService.Shared)
    {
    }

    public CompanyRecruitmentViewModel(Guid companyId, IRecruitmentApiService api) : base(
        "Tuyển dụng",
        "Quản lý tin tuyển dụng và trạng thái đăng tin.",
        [CreateStateRecord("Đang tải tin tuyển dụng…", "Đang tải")])
    {
        if (companyId == Guid.Empty)
            throw new ArgumentException("Công ty hiện tại không hợp lệ.", nameof(companyId));

        _companyId = companyId;
        _api = api ?? throw new ArgumentNullException(nameof(api));
    }

    public override bool IsRecruitmentManagement => true;
    public override string DataNotice => _isLoading
        ? "ĐANG TẢI TIN TUYỂN DỤNG TỪ TASKMIND API"
        : "DỮ LIỆU TỪ API · Hiện chỉ lưu tiêu đề và mã kỹ năng; mô tả, vị trí, lương và số hồ sơ chưa có trong hợp đồng API.";

    public Task InitializeAsync()
    {
        if (_isInitialized || _isLoading)
            return _initializationTask ?? Task.CompletedTask;

        _isLoading = true;
        OnPropertyChanged(nameof(DataNotice));
        _initializationTask = LoadPostingsAsync();
        return _initializationTask;
    }

    protected override CompanyManagementRecord ApplyAction(
        CompanyManagementRecord record,
        CompanyManagementAction action,
        string reason)
    {
        var (status, actions) = action.Key switch
        {
            "Publish" when record.Status == "Bản nháp" => ("Đang mở", (IReadOnlyList<CompanyManagementAction>)[Close, Cancel]),
            "Close" when record.Status == "Đang mở" => ("Đã đóng", (IReadOnlyList<CompanyManagementAction>)[]),
            "Cancel" when record.Status is "Bản nháp" or "Đang mở" =>
                ("Đã hủy", (IReadOnlyList<CompanyManagementAction>)[]),
            _ => throw new InvalidOperationException("Không thể thực hiện thao tác với tin tuyển dụng này.")
        };
        return record with { Status = status, Actions = actions };
    }

    protected override async Task<CompanyManagementRecord?> ApplyActionAsync(
        CompanyManagementRecord record,
        CompanyManagementAction action,
        string reason)
    {
        try
        {
            switch (action.Key)
            {
                case "Publish":
                    await _api.PublishAsync(record.Id);
                    break;
                case "Close":
                    await _api.CloseAsync(record.Id);
                    break;
                case "Cancel":
                    await _api.CancelAsync(record.Id, reason);
                    break;
                default:
                    throw new InvalidOperationException("Thao tác tin tuyển dụng không hợp lệ.");
            }

            return ApplyAction(record, action, reason);
        }
        catch (Exception exception) when (IsApiFailure(exception))
        {
            DialogMessage = $"Không thể cập nhật tin trên máy chủ: {exception.Message}";
            return null;
        }
    }

    protected override Task<string> GetActionSuccessMessageAsync(
        CompanyManagementRecord record,
        CompanyManagementAction action) =>
        Task.FromResult($"Đã cập nhật trạng thái tin “{record.Title}” trên máy chủ.");

    protected override CompanyManagementRecord CreateRecord()
    {
        var title = NewRecordTitle.Trim();
        return new CompanyManagementRecord(
            Guid.Empty,
            title,
            "Tin tuyển dụng",
            "Bản nháp",
            "API hiện chỉ lưu tiêu đề và danh sách mã kỹ năng bắt buộc.",
            "T",
            [new("Kỹ năng bắt buộc", "Chưa chọn")],
            [Publish, Cancel]);
    }

    protected override string? ValidateNewRecord() =>
        string.IsNullOrWhiteSpace(NewRecordTitle) ? "Vui lòng nhập tiêu đề tin tuyển dụng." : null;

    protected override async Task<CompanyManagementRecord?> PersistCreatedRecordAsync(
        CompanyManagementRecord record)
    {
        try
        {
            var id = await _api.CreateJobPostingAsync(_companyId, record.Title, Array.Empty<Guid>());
            if (Records.All(existing => existing.Id == Guid.Empty))
                Records.Clear();
            return record with { Id = id };
        }
        catch (Exception exception) when (IsApiFailure(exception))
        {
            DialogMessage = $"Không thể tạo tin tuyển dụng trên máy chủ: {exception.Message}";
            return null;
        }
    }

    protected override string GetCreateSuccessMessage(CompanyManagementRecord record) =>
        $"Đã tạo tin “{record.Title}” trên máy chủ ở trạng thái nháp.";

    private async Task LoadPostingsAsync()
    {
        try
        {
            var postings = await _api.ListCompanyJobPostingsAsync(_companyId);
            Records.Clear();
            foreach (var posting in postings)
                Records.Add(Map(posting));

            if (Records.Count == 0)
                Records.Add(CreateStateRecord("Chưa có tin tuyển dụng", "Chưa có dữ liệu"));

            SelectedRecord = Records[0];
            CanCreateNew = true;
            OnPropertyChanged(nameof(CanCreateNew));
            SetStatusMessage(postings.Count == 0 ? "Công ty chưa có tin tuyển dụng." : string.Empty);
            _isInitialized = true;
        }
        catch (Exception exception) when (IsApiFailure(exception))
        {
            Records.Clear();
            var errorRecord = CreateStateRecord("Không tải được tin tuyển dụng", "Không thể tải dữ liệu");
            Records.Add(errorRecord);
            SelectedRecord = errorRecord;
            CanCreateNew = false;
            OnPropertyChanged(nameof(CanCreateNew));
            SetStatusMessage($"Không thể tải tin tuyển dụng từ API: {exception.Message}");
        }
        finally
        {
            _isLoading = false;
            OnPropertyChanged(nameof(DataNotice));
        }
    }

    private static CompanyManagementRecord Map(RecruitmentApiService.JobPostingResponse posting)
    {
        var status = posting.Status switch
        {
            "Draft" => "Bản nháp",
            "Open" => "Đang mở",
            "Closed" => "Đã đóng",
            "Cancelled" => "Đã hủy",
            _ => throw new InvalidOperationException($"Trạng thái tin tuyển dụng không được hỗ trợ: {posting.Status}")
        };
        var actions = status switch
        {
            "Bản nháp" => (IReadOnlyList<CompanyManagementAction>)[Publish, Cancel],
            "Đang mở" => (IReadOnlyList<CompanyManagementAction>)[Close, Cancel],
            _ => Array.Empty<CompanyManagementAction>()
        };
        var skillIds = posting.RequiredSkillIds.ToArray();
        return new CompanyManagementRecord(
            posting.Id,
            posting.Title,
            posting.CompanyName,
            status,
            skillIds.Length == 0
                ? "Tin tuyển dụng chưa có mô tả trong dữ liệu API."
                : $"Tin tuyển dụng có {skillIds.Length} kỹ năng bắt buộc; API hiện chỉ trả mã kỹ năng.",
            "T",
            [
                new("Kỹ năng bắt buộc", skillIds.Length == 0
                    ? "Chưa có"
                    : $"{skillIds.Length} mã kỹ năng"),
                new("Tạo lúc", posting.CreatedAtUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm"))
            ],
            actions);
    }

    private static CompanyManagementRecord CreateStateRecord(string title, string status) =>
        new(Guid.Empty, title, "Tin tuyển dụng", status, string.Empty, "T",
            Array.Empty<CompanyManagementDetail>(), Array.Empty<CompanyManagementAction>());

    private static bool IsApiFailure(Exception exception) =>
        exception is TaskMindApiException or HttpRequestException or TaskCanceledException or
            InvalidOperationException or ArgumentException;
}
