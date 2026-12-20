using System.Globalization;
using TaskMind.Apps.Models.Admins;

namespace TaskMind.Apps.ViewModels.Admins;

public sealed class AdminBillingViewModel : AdminWorkflowViewModel
{
    private const string SystemIncomeGroup = "Dòng tiền hệ thống";
    private const string ReconciliationGroup = "Hóa đơn";
    private static readonly string[] BillingGroups = [SystemIncomeGroup, ReconciliationGroup];

    public AdminBillingViewModel() : base(
        "Doanh thu & hóa đơn",
        "Doanh thu theo báo cáo API và trạng thái hóa đơn do API quản lý.",
        Array.Empty<AdminWorkflowItem>(),
        groupOptions: BillingGroups)
    {
        _ = LoadBillingAsync();
    }

    public override string SummaryText
    {
        get
        {
            var items = OrderedItems.ToArray();
            if (SelectedGroup == SystemIncomeGroup)
            {
                var total = items.Where(item => item.Amount.HasValue).Sum(item => item.Amount!.Value);
                return $"Báo cáo doanh thu · {items.Length} dòng · Tổng {total.ToString("N0", CultureInfo.CurrentCulture)} VND";
            }

            var actionableCount = items.Count(item => item.CanProcess);
            return $"Hóa đơn API · {items.Length} hồ sơ · {actionableCount} có thể cập nhật trạng thái.";
        }
    }

    protected override AdminWorkflowItem ApplyWorkflowAction(
        AdminWorkflowItem item,
        string action,
        string reason,
        string supplement) =>
        throw new InvalidOperationException("Thao tác hóa đơn phải được lưu qua API.");

    protected override async Task<AdminWorkflowItem> ApplyWorkflowActionAsync(
        AdminWorkflowItem item, string action, string reason, string supplement)
    {
        if (item.Group != ReconciliationGroup)
            throw new InvalidOperationException("Báo cáo doanh thu chỉ đọc.");

        var targetStatus = action switch
        {
            "Phát hành" => "Issued",
            "Đánh dấu đã thanh toán" => "Paid",
            "Đánh dấu quá hạn" => "Overdue",
            _ => throw new InvalidOperationException("Trạng thái hóa đơn không được hỗ trợ.")
        };
        if (action == "Phát hành")
        {
            await AdminApiSupport.PostDataAsync<AdminApiSupport.InvoiceStatusDto>(
                $"admin/invoices/{item.Id}/issue");
        }
        else
        {
            await AdminApiSupport.PatchDataAsync<AdminApiSupport.InvoiceStatusDto>(
                $"admin/invoices/{item.Id}/status", new { Status = targetStatus, Note = reason });
        }

        return item with { Status = targetStatus, AvailableActions = Array.Empty<string>(), LastActionReason = reason };
    }

    protected override Task RefreshItemsAfterActionAsync() => LoadBillingAsync();

    private async Task LoadBillingAsync()
    {
        try
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var from = new DateOnly(today.Year, today.Month, 1);
            var invoicesTask = AdminApiSupport.GetDataAsync<AdminApiSupport.Page<AdminApiSupport.InvoiceDto>>(
                "admin/invoices?page=1&pageSize=100");
            var revenueTask = AdminApiSupport.GetDataAsync<AdminApiSupport.ReportDto>(
                $"admin/dashboard/revenue?from={from:yyyy-MM-dd}&to={today:yyyy-MM-dd}&groupBy=month");
            await Task.WhenAll(invoicesTask, revenueTask);

            var revenue = revenueTask.Result.Rows.Select(row => new AdminWorkflowItem(
                Guid.Empty, row.Label, row.Category, "Tổng hợp doanh thu từ báo cáo API.",
                "Đã ghi nhận", row.Date.ToString("dd/MM/yyyy"), Array.Empty<string>(),
                Amount: row.Amount, SourceType: row.Category,
                OccurredAtUtc: DateTime.SpecifyKind(row.Date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc),
                Group: SystemIncomeGroup));
            var invoices = invoicesTask.Result.Items.Select(invoice => new AdminWorkflowItem(
                invoice.Id, invoice.Number, invoice.CustomerName,
                $"Ngày theo API: {invoice.DueDate:dd/MM/yyyy}",
                invoice.Status, invoice.DueDate.ToString("dd/MM/yyyy"),
                invoice.Status.Equals("Pending", StringComparison.OrdinalIgnoreCase)
                    ? ["Phát hành"]
                    : invoice.Status.Equals("Issued", StringComparison.OrdinalIgnoreCase)
                        ? ["Đánh dấu đã thanh toán", "Đánh dấu quá hạn"]
                        : Array.Empty<string>(),
                Amount: invoice.Amount, SourceType: invoice.CustomerName, Group: ReconciliationGroup));
            ReplaceItems(revenue.Concat(invoices));
            SetDataNotice("Đã tải báo cáo doanh thu và hóa đơn từ API. API không cung cấp hàng đợi/chứng từ đối soát; lý do thay đổi trạng thái không được ghi bởi endpoint.");
        }
        catch (Exception exception)
        {
            ReplaceItems(Array.Empty<AdminWorkflowItem>());
            SetDataNotice($"Không thể tải hóa đơn/doanh thu từ API: {exception.Message}");
        }
    }
}
