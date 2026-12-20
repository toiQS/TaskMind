using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyContractsViewModel : CompanyManagementViewModel
{
    private readonly Guid _currentUserId;
    private readonly HashSet<Guid> _authorizedContractCreatorUserIds;
    private string _newContractPartner = string.Empty;
    private string _newContractValue = string.Empty;
    private string _newContractPeriod = string.Empty;
    private string _newContractPaymentTerms = string.Empty;
    private string _newContractContent = string.Empty;
    private string? _createdContractFilePath;
    private readonly Guid? _companyId = CompanyApiContext.CompanyId;

    private static readonly CompanyManagementAction Activate =
        new("Activate", "Kích hoạt", "Kích hoạt hợp đồng này?", false);
    private static readonly CompanyManagementAction Complete =
        new("Complete", "Hoàn thành", "Xác nhận hoàn thành hợp đồng này?", false);
    private static readonly CompanyManagementAction Dispute =
        new("Dispute", "Mở tranh chấp", "Mở tranh chấp cho hợp đồng này?", false);
    private static readonly CompanyManagementAction Cancel =
        new("Cancel", "Hủy hợp đồng", "Hủy hợp đồng này?", false);

    public CompanyContractsViewModel(
        Guid currentUserId,
        HashSet<Guid> authorizedContractCreatorUserIds,
        ObservableCollection<CompanyContractPermissionOption> contractPermissions) : base(
        "Hợp đồng",
        "Xem thông tin hợp đồng trao đổi và quản lý các thao tác khả dụng.",
        [
            CreateContract(Guid.NewGuid(), "Hợp đồng GreenTech", "GreenTech · Đối tác: Sao Mai",
                "Đang thương lượng", "Phát triển và triển khai mô-đun quản lý năng lượng.",
                [
                    new("Bên A", "Công ty Sao Mai · Đại diện: Nguyễn Hoàng Yến"),
                    new("Bên B", "GreenTech · Đại diện: Trần Minh Phúc"),
                    new("Giá trị", "120.000.000 VND"),
                    new("Thời hạn", "01/12/2026 - 28/02/2027"),
                    new("Thanh toán", "30% khi ký, 40% khi nghiệm thu bản thử nghiệm, 30% khi bàn giao")
                ],
                """
                ĐIỀU 1. PHẠM VI CÔNG VIỆC
                Bên B phát triển và triển khai mô-đun quản lý năng lượng theo yêu cầu đã thống nhất. Sản phẩm bao gồm giao diện theo dõi mức tiêu thụ, báo cáo tổng hợp và chức năng cảnh báo ngưỡng sử dụng.

                ĐIỀU 2. TIẾN ĐỘ VÀ NGHIỆM THU
                Thời gian thực hiện từ ngày 01/12/2026 đến ngày 28/02/2027. Bên B bàn giao bản thử nghiệm, tài liệu hướng dẫn và mã nguồn theo các mốc đã thống nhất. Bên A phản hồi nghiệm thu trong vòng 5 ngày làm việc kể từ khi nhận bàn giao.

                ĐIỀU 3. GIÁ TRỊ VÀ THANH TOÁN
                Tổng giá trị hợp đồng là 120.000.000 VND. Bên A thanh toán 30% khi ký, 40% sau nghiệm thu bản thử nghiệm và 30% sau khi nghiệm thu bàn giao cuối cùng.

                ĐIỀU 4. TRÁCH NHIỆM CÁC BÊN
                Bên A cung cấp yêu cầu, dữ liệu và đầu mối phối hợp cần thiết. Bên B thực hiện đúng phạm vi, tiến độ, bảo mật dữ liệu và khắc phục lỗi thuộc phạm vi công việc trong thời hạn bảo hành 60 ngày sau nghiệm thu.

                ĐIỀU 5. BẢO MẬT VÀ CHẤM DỨT
                Các bên không tiết lộ thông tin nhận được trong quá trình thực hiện hợp đồng cho bên thứ ba nếu chưa có sự đồng ý bằng văn bản. Việc chấm dứt, xử lý vi phạm và giải quyết tranh chấp được thực hiện theo thỏa thuận bằng văn bản giữa hai bên.

                ĐIỀU 6. HIỆU LỰC
                Hợp đồng có hiệu lực kể từ ngày được đại diện hợp lệ của hai bên ký xác nhận.
                """,
                [Activate, Dispute, Cancel]),
            CreateContract(Guid.NewGuid(), "Hợp đồng nền tảng học tập", "Giai đoạn 2 · Đối tác: EduNext",
                "Đang thực hiện", "Mở rộng nền tảng học tập và triển khai các tính năng giai đoạn 2.",
                [
                    new("Bên A", "Công ty Sao Mai · Đại diện: Nguyễn Hoàng Yến"),
                    new("Bên B", "EduNext · Đại diện: Lê Thanh Tùng"),
                    new("Giá trị", "85.000.000 VND"),
                    new("Thời hạn", "15/11/2026 - 15/01/2027"),
                    new("Thanh toán", "50% khi bắt đầu, 50% sau nghiệm thu")
                ],
                """
                ĐIỀU 1. PHẠM VI CÔNG VIỆC
                Bên B mở rộng nền tảng học tập hiện có, bao gồm quản lý lớp học, theo dõi tiến độ học viên, thông báo và báo cáo kết quả học tập; đồng thời triển khai lên môi trường vận hành do Bên A chỉ định.

                ĐIỀU 2. TIẾN ĐỘ VÀ BÀN GIAO
                Thời gian thực hiện từ ngày 15/11/2026 đến ngày 15/01/2027. Hồ sơ bàn giao gồm phần mềm đã triển khai, tài liệu quản trị, hướng dẫn sử dụng và biên bản nghiệm thu.

                ĐIỀU 3. GIÁ TRỊ VÀ THANH TOÁN
                Tổng giá trị hợp đồng là 85.000.000 VND. Bên A thanh toán 50% khi bắt đầu triển khai và 50% còn lại sau khi hai bên ký biên bản nghiệm thu.

                ĐIỀU 4. TRÁCH NHIỆM VÀ HỖ TRỢ
                Bên A cung cấp quyền truy cập và dữ liệu thử nghiệm cần thiết. Bên B bảo đảm tính toàn vẹn dữ liệu khi triển khai, hướng dẫn đội ngũ vận hành và hỗ trợ xử lý lỗi trong 30 ngày sau bàn giao.

                ĐIỀU 5. SỞ HỮU VÀ BẢO MẬT
                Dữ liệu học viên thuộc quyền quản lý của Bên A. Các bên bảo mật thông tin truy cập và không sử dụng dữ liệu ngoài phạm vi hợp đồng.

                ĐIỀU 6. HIỆU LỰC VÀ GIẢI QUYẾT TRANH CHẤP
                Hợp đồng có hiệu lực từ ngày ký. Mọi thay đổi phạm vi hoặc chi phí phải được hai bên xác nhận bằng văn bản; tranh chấp được ưu tiên giải quyết thông qua thương lượng.
                """,
                [Complete, Dispute, Cancel]),
            CreateContract(Guid.NewGuid(), "Hợp đồng tư vấn sản phẩm", "Tư vấn trải nghiệm người dùng",
                "Đã hoàn thành", "Tư vấn và đánh giá trải nghiệm sản phẩm doanh nghiệp.",
                [
                    new("Bên A", "Công ty Sao Mai · Đại diện: Nguyễn Hoàng Yến"),
                    new("Bên B", "Design Lab · Đại diện: Phạm Thu Trang"),
                    new("Giá trị", "24.000.000 VND"),
                    new("Thời hạn", "01/10/2026 - 31/10/2026"),
                    new("Thanh toán", "Thanh toán một lần sau khi bàn giao báo cáo")
                ],
                """
                ĐIỀU 1. PHẠM VI DỊCH VỤ
                Bên B thực hiện đánh giá trải nghiệm người dùng cho sản phẩm của Bên A, phỏng vấn người dùng theo mẫu thống nhất, phân tích luồng sử dụng và đề xuất phương án cải thiện giao diện.

                ĐIỀU 2. SẢN PHẨM BÀN GIAO
                Bên B bàn giao báo cáo đánh giá, danh sách vấn đề ưu tiên, đề xuất cải thiện và bản trình bày kết quả. Dịch vụ hoàn thành sau khi Bên A tiếp nhận đủ các tài liệu nêu trên.

                ĐIỀU 3. GIÁ TRỊ VÀ THANH TOÁN
                Tổng phí dịch vụ là 24.000.000 VND, thanh toán một lần trong vòng 10 ngày làm việc kể từ ngày hai bên xác nhận bàn giao.

                ĐIỀU 4. TRÁCH NHIỆM CÁC BÊN
                Bên A cung cấp tài liệu sản phẩm và bố trí người phối hợp. Bên B thực hiện dịch vụ độc lập, bảo đảm tính chuyên môn và trình bày rõ căn cứ của các khuyến nghị.

                ĐIỀU 5. BẢO MẬT VÀ QUYỀN SỬ DỤNG
                Các bên bảo mật tài liệu chưa công bố. Sau khi hoàn tất nghĩa vụ thanh toán, Bên A được quyền sử dụng các báo cáo và khuyến nghị bàn giao cho hoạt động phát triển sản phẩm nội bộ.

                ĐIỀU 6. HIỆU LỰC
                Hợp đồng có hiệu lực từ ngày ký và kết thúc khi các bên hoàn tất nghĩa vụ đã thỏa thuận.
                """,
                [])
        ],
        canCreateNew: currentUserId != Guid.Empty)
    {
        ArgumentNullException.ThrowIfNull(authorizedContractCreatorUserIds);
        ArgumentNullException.ThrowIfNull(contractPermissions);
        _currentUserId = currentUserId;
        _authorizedContractCreatorUserIds = authorizedContractCreatorUserIds;
        ContractPermissions = contractPermissions;
        ReplaceRecords([]);
        DataNotice = "Đang tải hợp đồng từ API...";
        _ = LoadAsync();
    }

    public override bool IsContractManagement => true;
    public bool IsInitialCompanyRegistrant =>
        _currentUserId == CompanyInformationViewModel.DemoInitialAdminUserId;
    public override bool ShowContractPermissionManagement => IsInitialCompanyRegistrant;
    public override IReadOnlyList<CompanyContractPermissionOption> ContractPermissions { get; }
    public override string ContractAccessNotice => CanCreateNew
        ? "Bạn có quyền khởi tạo hợp đồng. Hợp đồng mới chỉ được tạo sau khi lưu tệp điện tử."
        : "Bạn chỉ có thể xem hợp đồng. Quyền khởi tạo hợp đồng do người đăng ký công ty cấp.";

    public string NewContractPartner
    {
        get => _newContractPartner;
        set => SetProperty(ref _newContractPartner, value);
    }

    public string NewContractValue
    {
        get => _newContractValue;
        set => SetProperty(ref _newContractValue, value);
    }

    public string NewContractPeriod
    {
        get => _newContractPeriod;
        set => SetProperty(ref _newContractPeriod, value);
    }

    public string NewContractPaymentTerms
    {
        get => _newContractPaymentTerms;
        set => SetProperty(ref _newContractPaymentTerms, value);
    }

    public string NewContractContent
    {
        get => _newContractContent;
        set => SetProperty(ref _newContractContent, value);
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

    protected override async Task<CompanyManagementRecord> ApplyActionAsync(
        CompanyManagementRecord record, CompanyManagementAction action, string reason)
    {
        if (_companyId is not { } companyId)
            throw new ApiServices.ApiException("Không tìm thấy mã công ty trong phiên đăng nhập.");

        var decision = action.Key switch
        {
            "Activate" => "accept",
            "Complete" => "complete",
            "Dispute" => "dispute",
            "Cancel" => "cancel",
            _ => throw new InvalidOperationException("Thao tác hợp đồng không được hỗ trợ.")
        };
        var response = await CompanyApiContext.PostRequiredAsync<ContractResponse>(
            $"companies/{companyId:D}/contracts/{record.Id:D}/decisions",
            new { Decision = decision, Note = reason });
        return record with
        {
            Status = ToStatusLabel(response.Status),
            Actions = ActionsForStatus(response.Status)
        };
    }

    protected override async Task<CompanyManagementRecord> PersistCreatedRecordAsync(CompanyManagementRecord record)
    {
        if (_companyId is not { } companyId)
            throw new ApiServices.ApiException("Không tìm thấy mã công ty trong phiên đăng nhập.");

        TryParseContractValue(NewContractValue, out var value);
        ParseContractPeriod(NewContractPeriod, out var startsOn, out var endsOn);
        var response = await CompanyApiContext.PostRequiredAsync<ContractResponse>(
            $"companies/{companyId:D}/contracts",
            new
            {
                Title = record.Title,
                Terms = record.ElectronicContent ?? NewContractContent.Trim(),
                Amount = value,
                StartsOn = startsOn,
                EndsOn = endsOn
            });
        return record with
        {
            Id = response.Id,
            Title = response.Title,
            Status = ToStatusLabel(response.Status),
            Actions = ActionsForStatus(response.Status)
        };
    }

    private async Task LoadAsync()
    {
        if (_companyId is not { } companyId)
        {
            DataNotice = "Không tìm thấy mã công ty trong phiên đăng nhập.";
            return;
        }

        try
        {
            var page = await CompanyApiContext.GetRequiredAsync<CompanyApiContext.Page<ContractResponse>>(
                $"companies/{companyId:D}/contracts?page=1&pageSize=100");
            ReplaceRecords(page.Items.Select(ToRecord));
            DataNotice = "DỮ LIỆU TỪ API · Nội dung điều khoản không được trả về; ghi chú quyết định không được lưu.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            ReplaceRecords([]);
            DataNotice = exception.Message;
        }
    }

    private static CompanyManagementRecord ToRecord(ContractResponse item)
    {
        var details = new List<CompanyManagementDetail>();
        if (item.Amount.HasValue)
            details.Add(new("Giá trị", $"{item.Amount.Value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))} VND"));
        if (item.StartsOn.HasValue || item.EndsOn.HasValue)
            details.Add(new("Thời hạn", $"{item.StartsOn:dd/MM/yyyy} - {item.EndsOn:dd/MM/yyyy}"));
        return CreateContract(item.Id, item.Title, string.Empty, ToStatusLabel(item.Status),
            string.Empty, details, string.Empty, ActionsForStatus(item.Status));
    }

    private static string ToStatusLabel(string status) => status.ToLowerInvariant() switch
    {
        "active" or "inprogress" => "Đang thực hiện",
        "completed" => "Đã hoàn thành",
        "disputed" => "Đang tranh chấp",
        "cancelled" or "canceled" => "Đã hủy",
        _ => "Đang thương lượng"
    };

    private static IReadOnlyList<CompanyManagementAction> ActionsForStatus(string status) =>
        status.ToLowerInvariant() switch
        {
            "negotiating" => [Activate, Dispute, Cancel],
            "active" or "inprogress" => [Complete, Dispute, Cancel],
            _ => []
        };

    private static void ParseContractPeriod(string value, out DateOnly? startsOn, out DateOnly? endsOn)
    {
        startsOn = null;
        endsOn = null;
        var parts = value.Split('-', StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
            return;
        if (DateOnly.TryParseExact(parts[0], "dd/MM/yyyy", CultureInfo.GetCultureInfo("vi-VN"), DateTimeStyles.None, out var start) &&
            DateOnly.TryParseExact(parts[1], "dd/MM/yyyy", CultureInfo.GetCultureInfo("vi-VN"), DateTimeStyles.None, out var end))
        {
            startsOn = start;
            endsOn = end;
        }
    }

    private sealed record ContractResponse(Guid Id, string Title, string Status, DateOnly? StartsOn, DateOnly? EndsOn, decimal? Amount);

    protected override void ResetNewRecordFields()
    {
        NewContractPartner = string.Empty;
        NewContractValue = string.Empty;
        NewContractPeriod = string.Empty;
        NewContractPaymentTerms = string.Empty;
        NewContractContent = string.Empty;
        _createdContractFilePath = null;
    }

    protected override string? ValidateNewRecord()
    {
        if (!CanCreateNew || (!IsInitialCompanyRegistrant &&
                              !_authorizedContractCreatorUserIds.Contains(_currentUserId)))
            throw new UnauthorizedAccessException("Bạn chưa được cấp quyền khởi tạo hợp đồng.");

        if (string.IsNullOrWhiteSpace(NewContractPartner) ||
            string.IsNullOrWhiteSpace(NewContractPeriod) ||
            string.IsNullOrWhiteSpace(NewContractPaymentTerms) ||
            string.IsNullOrWhiteSpace(NewRecordDescription) ||
            string.IsNullOrWhiteSpace(NewContractContent))
            return "Vui lòng nhập đầy đủ đối tác, thời hạn, thanh toán, phạm vi và nội dung hợp đồng.";

        if (!TryParseContractValue(NewContractValue, out var value) || value <= 0)
            return "Giá trị hợp đồng phải là số lớn hơn 0.";

        return null;
    }

    protected override CompanyManagementRecord CreateRecord()
    {
        if (!CanCreateNew || (!IsInitialCompanyRegistrant &&
                              !_authorizedContractCreatorUserIds.Contains(_currentUserId)))
            throw new UnauthorizedAccessException("Bạn chưa được cấp quyền khởi tạo hợp đồng.");
        if (!TryParseContractValue(NewContractValue, out var value) || value <= 0)
            throw new InvalidOperationException("Giá trị hợp đồng không hợp lệ.");

        var contractId = Guid.NewGuid();
        var contractTitle = NewRecordTitle.Trim();
        var partner = NewContractPartner.Trim();
        var contractValue = value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
        var electronicContent = string.Join(Environment.NewLine + Environment.NewLine,
        [
            "ĐIỀU 1. PHẠM VI CÔNG VIỆC",
            NewRecordDescription.Trim(),
            "ĐIỀU 2. THỜI HẠN THỰC HIỆN",
            NewContractPeriod.Trim(),
            "ĐIỀU 3. GIÁ TRỊ VÀ THANH TOÁN",
            $"Giá trị hợp đồng: {contractValue} VND. {NewContractPaymentTerms.Trim()}",
            "ĐIỀU 4. NỘI DUNG THỎA THUẬN",
            NewContractContent.Trim(),
            "ĐIỀU 5. BẢO MẬT VÀ TRÁCH NHIỆM",
            "Hai bên có trách nhiệm bảo mật thông tin nhận được trong quá trình thực hiện hợp đồng và phối hợp thực hiện đúng các nội dung đã thống nhất.",
            "ĐIỀU 6. HIỆU LỰC",
            "Hợp đồng có hiệu lực kể từ ngày được đại diện hợp lệ của hai bên ký xác nhận."
        ]);

        return CreateContract(
            contractId,
            contractTitle,
            $"{partner} · Đối tác: Công ty Sao Mai",
            "Đang thương lượng",
            NewRecordDescription.Trim(),
            [
                new("Bên A", "Công ty Sao Mai · Đại diện: Nguyễn Hoàng Yến"),
                new("Bên B", partner),
                new("Giá trị", $"{contractValue} VND"),
                new("Thời hạn", NewContractPeriod.Trim()),
                new("Thanh toán", NewContractPaymentTerms.Trim())
            ],
            electronicContent,
            [Activate, Dispute, Cancel]);
    }

    protected override bool TryPersistCreatedRecord(CompanyManagementRecord record)
    {
        var safeTitle = string.Join("_", record.Title.Split(Path.GetInvalidFileNameChars(),
            StringSplitOptions.RemoveEmptyEntries));
        var dialog = new SaveFileDialog
        {
            Title = "Lưu hợp đồng điện tử trước khi khởi tạo",
            Filter = "Văn bản UTF-8 (*.txt)|*.txt",
            FileName = $"{record.Id}_{safeTitle}.txt",
            DefaultExt = ".txt",
            AddExtension = true
        };
        if (dialog.ShowDialog() != true)
        {
            DialogMessage = "Chưa khởi tạo hợp đồng. Hãy lưu tệp điện tử để hoàn tất.";
            return false;
        }

        try
        {
            File.WriteAllText(dialog.FileName, BuildElectronicContractText(record),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            _createdContractFilePath = dialog.FileName;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            DialogMessage = $"Không thể lưu hợp đồng điện tử, hợp đồng chưa được khởi tạo: {exception.Message}";
            return false;
        }
    }

    protected override string GetCreateSuccessMessage(CompanyManagementRecord record) =>
        $"Đã khởi tạo “{record.Title}” và lưu hợp đồng điện tử tại: {_createdContractFilePath}";

    private static bool TryParseContractValue(string value, out decimal amount) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.CurrentCulture, out amount) ||
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.GetCultureInfo("vi-VN"), out amount);

    private static CompanyManagementRecord CreateContract(
        Guid id,
        string title,
        string subtitle,
        string status,
        string description,
        IReadOnlyList<CompanyManagementDetail> details,
        string electronicContent,
        IReadOnlyList<CompanyManagementAction> actions) =>
        new(id, title, subtitle, status, description, "H", details, actions, ElectronicContent: electronicContent);
}

