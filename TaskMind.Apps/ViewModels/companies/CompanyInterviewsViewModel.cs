using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyInterviewsViewModel : CompanyManagementViewModel
{
    private static readonly CompanyManagementAction Confirm =
        new("Confirm", "Xác nhận lịch", "Xác nhận lịch phỏng vấn này?", false);
    private static readonly CompanyManagementAction Complete =
        new("Complete", "Hoàn tất phỏng vấn", "Đánh dấu buổi phỏng vấn đã hoàn tất?", false);
    private static readonly CompanyManagementAction Cancel =
        new("Cancel", "Hủy lịch", "Hủy lịch phỏng vấn này?", false);

    public CompanyInterviewsViewModel() : base(
        "Phỏng vấn",
        "Theo dõi lịch, ứng viên và kết quả các buổi phỏng vấn tuyển dụng.",
        [])
    {
        DataNotice = "Đang tải lịch phỏng vấn từ API...";
        _ = LoadAsync();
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

    protected override async Task<CompanyManagementRecord> ApplyActionAsync(
        CompanyManagementRecord record, CompanyManagementAction action, string reason)
    {
        var companyId = CompanyApiContext.CompanyId ??
                        throw new ApiServices.ApiException("Không tìm thấy mã công ty trong phiên đăng nhập.");
        var status = action.Key switch
        {
            "Complete" => "Completed",
            "Cancel" => "Cancelled",
            _ => throw new InvalidOperationException("Thao tác phỏng vấn không được hỗ trợ.")
        };
        var response = await CompanyApiContext.PatchRequiredAsync<AppointmentResponse>(
            $"companies/{companyId:D}/appointments/{record.Id:D}/status", new { Status = status });
        return record with
        {
            Status = response.Status.Equals("Completed", StringComparison.OrdinalIgnoreCase) ? "Đã hoàn thành" : "Đã hủy",
            Actions = []
        };
    }

    private async Task LoadAsync()
    {
        var companyId = CompanyApiContext.CompanyId;
        if (companyId is null)
        {
            DataNotice = "Không tìm thấy mã công ty trong phiên đăng nhập.";
            return;
        }
        try
        {
            var page = await CompanyApiContext.GetRequiredAsync<CompanyApiContext.Page<AppointmentResponse>>(
                $"companies/{companyId:D}/appointments");
            ReplaceRecords(page.Items
                .Where(item => item.Category.Contains("Interview", StringComparison.OrdinalIgnoreCase) ||
                               item.Category.Contains("Phỏng vấn", StringComparison.OrdinalIgnoreCase))
                .Select(ToRecord));
            DataNotice = "DỮ LIỆU TỪ API · Chỉ lịch có danh mục phỏng vấn được hiển thị.";
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or ApiServices.ApiException)
        {
            ReplaceRecords([]);
            DataNotice = exception.Message;
        }
    }

    private static CompanyManagementRecord ToRecord(AppointmentResponse item)
    {
        var status = item.Status.ToLowerInvariant() switch
        {
            "completed" => "Đã hoàn thành",
            "cancelled" or "canceled" => "Đã hủy",
            "confirmed" => "Đã xác nhận",
            _ => "Chờ xác nhận"
        };
        IReadOnlyList<CompanyManagementAction> actions = status switch
        {
            "Đã xác nhận" => [Complete, Cancel],
            "Chờ xác nhận" => [Complete, Cancel],
            _ => []
        };
        return CreateInterview(item.Id, item.Title, item.Category, status, item.Category,
            [
                new("Thời gian", $"{item.StartsAt.ToLocalTime():dd/MM/yyyy HH:mm} - {item.EndsAt.ToLocalTime():HH:mm}"),
                new("Hình thức", item.Location)
            ], actions);
    }

    private sealed record AppointmentResponse(
        Guid Id, string Title, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Location, string Category, string Status);

    private static CompanyManagementRecord CreateInterview(
        Guid id,
        string title,
        string subtitle,
        string status,
        string description,
        IReadOnlyList<CompanyManagementDetail> details,
        IReadOnlyList<CompanyManagementAction> actions) =>
        new(id, title, subtitle, status, description, "P", details, actions);
}

