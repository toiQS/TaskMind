using System.Globalization;
using TaskMind.Apps.Models.Admins;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminBillingViewModel : AdminWorkflowViewModel
{
    private const string SystemIncomeGroup = "Dòng tiền hệ thống";
    private const string ReconciliationGroup = "Hóa đơn cần đối soát";
    private static readonly DateTime NowUtc = DateTime.UtcNow;
    private static readonly string[] BillingGroups =
    [
        SystemIncomeGroup,
        ReconciliationGroup
    ];

    public AdminBillingViewModel() : base(
        "Dòng tiền hệ thống & đối soát hóa đơn",
        "Dòng tiền nền tảng được tự động ghi nhận; hóa đơn tổ chức có giao dịch bất thường được chuyển vào hàng chờ đối soát.",
        [
            new(Guid.NewGuid(), "Phí nền tảng · Công ty Sao Mai", "CompanySubscription · Đối tác chi trả",
                "Khoản phí nền tảng do đối tác thanh toán; hệ thống tự ghi nhận dòng tiền.",
                "Đã tự động ghi nhận", "10 phút trước", Array.Empty<string>(),
                Amount: 12_000_000m, SourceType: "CompanySubscription",
                OccurredAtUtc: NowUtc.AddMinutes(-10), Group: SystemIncomeGroup),
            new(Guid.NewGuid(), "Phí giao dịch · Dự án GreenTech", "ExchangeFee · Trích từ giao dịch",
                "Phần phí nền tảng được trích tự động từ giao dịch hoàn tất.",
                "Đã tự động ghi nhận", "35 phút trước", Array.Empty<string>(),
                Amount: 3_500_000m, SourceType: "ExchangeFee",
                OccurredAtUtc: NowUtc.AddMinutes(-35), Group: SystemIncomeGroup),
            new(Guid.NewGuid(), "Phí giao dịch · Dự án nền tảng học tập", "ExchangeFee · Trích từ giao dịch",
                "Phần phí nền tảng được trích tự động từ giao dịch hoàn tất.",
                "Đã tự động ghi nhận", "Hôm qua", Array.Empty<string>(),
                Amount: 1_250_000m, SourceType: "ExchangeFee",
                OccurredAtUtc: NowUtc.AddDays(-1).AddHours(-1), Group: SystemIncomeGroup),
            new(Guid.NewGuid(), "Phí nền tảng · Trung tâm Kỹ năng Mở", "SchoolSubscription · Đối tác chi trả",
                "Khoản phí nền tảng do đối tác thanh toán; hệ thống tự ghi nhận dòng tiền.",
                "Đã tự động ghi nhận", "2 ngày trước", Array.Empty<string>(),
                Amount: 4_500_000m, SourceType: "SchoolSubscription",
                OccurredAtUtc: NowUtc.AddDays(-2), Group: SystemIncomeGroup),
            new(Guid.NewGuid(), "Phí giao dịch · Dự án cộng đồng", "ExchangeFee · Trích từ giao dịch",
                "Phần phí nền tảng được trích tự động từ giao dịch hoàn tất.",
                "Đã tự động ghi nhận", "4 ngày trước", Array.Empty<string>(),
                Amount: 900_000m, SourceType: "ExchangeFee",
                OccurredAtUtc: NowUtc.AddDays(-4), Group: SystemIncomeGroup),
            new(Guid.NewGuid(), "Phí nền tảng · Công ty Mặt Trời", "CompanySubscription · Đối tác chi trả",
                "Khoản phí nền tảng do đối tác thanh toán; hệ thống tự ghi nhận dòng tiền.",
                "Đã tự động ghi nhận", "5 ngày trước", Array.Empty<string>(),
                Amount: 5_000_000m, SourceType: "CompanySubscription",
                OccurredAtUtc: NowUtc.AddDays(-5), Group: SystemIncomeGroup),
            new(Guid.NewGuid(), "Phí nền tảng · Trường Công nghệ Số", "SchoolSubscription · Đối tác chi trả",
                "Khoản phí nền tảng do đối tác thanh toán; hệ thống tự ghi nhận dòng tiền.",
                "Đã tự động ghi nhận", "6 ngày trước", Array.Empty<string>(),
                Amount: 7_000_000m, SourceType: "SchoolSubscription",
                OccurredAtUtc: NowUtc.AddDays(-6), Group: SystemIncomeGroup),
            new(Guid.NewGuid(), "Công ty Ánh Dương · giao dịch GD-2408", "Cơ sở việc làm · Chênh lệch phí",
                "Số phí trên hóa đơn khác với mức phí trong thỏa thuận giao dịch.",
                "Chờ xử lý", "Vừa tiếp nhận", ["Yêu cầu bổ sung chứng từ"],
                Amount: 2_000_000m, SourceType: "Company",
                OccurredAtUtc: NowUtc.AddMinutes(-20), Group: ReconciliationGroup),
            new(Guid.NewGuid(), "Trường Công nghệ Số · giao dịch GD-2391", "Cơ sở giảng dạy · Thiếu đối soát",
                "Hồ sơ đang chờ trường gửi biên bản và chứng từ thanh toán.",
                "Chờ bổ sung chứng từ", "Hôm qua", ["Ghi nhận đã nhận chứng từ"],
                LastActionReason: "Đã yêu cầu biên bản đối soát và chứng từ thanh toán.",
                Amount: 8_000_000m, SourceType: "School",
                OccurredAtUtc: NowUtc.AddDays(-1), Group: ReconciliationGroup),
            new(Guid.NewGuid(), "Công ty Sao Mai · giao dịch GD-2374", "Cơ sở việc làm · Sai lệch thỏa thuận",
                "Đã nhận đủ hồ sơ; cần đối chiếu số tiền thực tế với thỏa thuận.",
                "Đang đối soát", "2 ngày trước", ["Xác nhận giao dịch", "Từ chối giao dịch"],
                Amount: 12_000_000m, SourceType: "Company",
                OccurredAtUtc: NowUtc.AddDays(-2), Group: ReconciliationGroup)
        ],
        groupOptions: BillingGroups)
    {
    }

    public override string SummaryText
    {
        get
        {
            var items = OrderedItems.ToArray();
            if (SelectedGroup == SystemIncomeGroup)
            {
                var totals = items
                    .Where(item => item.Amount.HasValue)
                    .GroupBy(item => new
                    {
                        Period = item.OccurredAtUtc?.ToString("yyyy-MM") ?? "Chưa rõ tháng",
                        Source = item.SourceType ?? "Other"
                    })
                    .OrderBy(group => group.Key.Period, StringComparer.Ordinal)
                    .ThenBy(group => group.Key.Source, StringComparer.Ordinal)
                    .Select(group =>
                        $"{group.Key.Period} · {group.Key.Source}: " +
                        $"{group.Sum(item => item.Amount!.Value).ToString("N0", CultureInfo.CurrentCulture)} VND")
                    .ToArray();
                var total = items.Where(item => item.Amount.HasValue).Sum(item => item.Amount!.Value);
                return $"Dòng tiền tự ghi nhận · {items.Length} khoản · Tổng " +
                       $"{total.ToString("N0", CultureInfo.CurrentCulture)} VND · " +
                       $"Nhóm theo nguồn/tháng: {string.Join(" | ", totals)}";
            }

            var completedCount = items.Count(item => item.Status is "Đã xác nhận" or "Từ chối");
            var waitingCount = items.Length - completedCount;
            return $"Đối soát hóa đơn tổ chức · {items.Length} hồ sơ · " +
                   $"{waitingCount} đang chờ xử lý · {completedCount} đã có kết quả.";
        }
    }

    protected override AdminWorkflowItem ApplyWorkflowAction(
        AdminWorkflowItem item,
        string action,
        string reason,
        string supplement)
    {
        if (item.Group != ReconciliationGroup)
            throw new InvalidOperationException("Dòng tiền hệ thống chỉ được ghi nhận tự động.");

        return (action, item.Status) switch
        {
            ("Yêu cầu bổ sung chứng từ", "Chờ xử lý") => item with
            {
                Status = "Chờ bổ sung chứng từ",
                Description = $"Đã yêu cầu bổ sung: {supplement}. Hồ sơ đang chờ tổ chức cung cấp.",
                AvailableActions = ["Ghi nhận đã nhận chứng từ"],
                LastActionReason = reason
            },
            ("Ghi nhận đã nhận chứng từ", "Chờ bổ sung chứng từ") => item with
            {
                Status = "Đang đối soát",
                Description = "Đã nhận chứng từ; chờ admin đối chiếu với thỏa thuận giao dịch.",
                AvailableActions = ["Xác nhận giao dịch", "Từ chối giao dịch"],
                LastActionReason = reason
            },
            ("Xác nhận giao dịch", "Đang đối soát") => item with
            {
                Status = "Đã xác nhận",
                Description = "Giao dịch đã được xác nhận trong phiên xem trước.",
                AvailableActions = Array.Empty<string>(),
                LastActionReason = reason
            },
            ("Từ chối giao dịch", "Đang đối soát") => item with
            {
                Status = "Từ chối",
                Description = "Giao dịch đã bị từ chối trong phiên xem trước.",
                AvailableActions = Array.Empty<string>(),
                LastActionReason = reason
            },
            _ => throw new ArgumentOutOfRangeException(nameof(action), action,
                "Thao tác đối soát hóa đơn không hợp lệ.")
        };
    }
}
