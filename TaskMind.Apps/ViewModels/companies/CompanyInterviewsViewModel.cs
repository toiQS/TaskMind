using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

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
            CreateInterview(Guid.NewGuid(), "Nguyễn Minh Anh", "Product Designer · Vòng chuyên môn",
                "Chờ xác nhận", "Trao đổi kinh nghiệm thiết kế sản phẩm và giải quyết bài toán trải nghiệm.",
                [new("Thời gian", "02/12/2026 · 14:00"), new("Hình thức", "Trực tuyến"), new("Người phỏng vấn", "Phạm Quốc Bảo"), new("Tin tuyển dụng", "Product Designer")],
                [Confirm, Cancel]),
            CreateInterview(Guid.NewGuid(), "Trần Quốc Huy", "Backend Developer · Vòng kỹ thuật",
                "Đã xác nhận", "Đánh giá kiến thức backend, thiết kế API và xử lý dữ liệu.",
                [new("Thời gian", "03/12/2026 · 09:30"), new("Hình thức", "Trực tiếp · Phòng họp tầng 3"), new("Người phỏng vấn", "Lê Minh Khang"), new("Tin tuyển dụng", "Backend Developer")],
                [Complete, Cancel]),
            CreateInterview(Guid.NewGuid(), "Lê Thu Hà", "Product Designer · Vòng làm quen",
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
        Guid id,
        string title,
        string subtitle,
        string status,
        string description,
        IReadOnlyList<CompanyManagementDetail> details,
        IReadOnlyList<CompanyManagementAction> actions) =>
        new(id, title, subtitle, status, description, "P", details, actions);
}

