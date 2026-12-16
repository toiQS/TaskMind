using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyAppointmentsViewModel : CompanyManagementViewModel
{
    private static readonly CompanyManagementAction Complete =
        new("Complete", "Đánh dấu hoàn thành", "Đánh dấu lịch hẹn đã hoàn thành?", false);
    private static readonly CompanyManagementAction Cancel =
        new("Cancel", "Hủy lịch hẹn", "Hủy lịch hẹn này?", true);

    public CompanyAppointmentsViewModel(StaffDepartmentRole departmentRole) : base(
        "Lịch hẹn",
        GetDescription(departmentRole),
        GetAppointments(departmentRole))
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
        Guid id,
        string title,
        string subtitle,
        string status,
        string description,
        IReadOnlyList<CompanyManagementDetail> details,
        IReadOnlyList<CompanyManagementAction> actions) =>
        new(id, title, subtitle, status, description, "L", details, actions);

    private static string GetDescription(StaffDepartmentRole departmentRole) => departmentRole switch
    {
        StaffDepartmentRole.ProjectManagement => "Theo dõi lịch làm việc liên quan đến các dự án kỹ thuật.",
        StaffDepartmentRole.HumanResources => "Theo dõi lịch phỏng vấn và hoạt động tuyển dụng.",
        _ => throw new ArgumentOutOfRangeException(nameof(departmentRole), departmentRole, "Vai trò không có quyền quản lý lịch hẹn.")
    };

    private static IEnumerable<CompanyManagementRecord> GetAppointments(StaffDepartmentRole departmentRole)
    {
        var appointments = new[]
        {
            CreateAppointment(Guid.NewGuid(), "Rà soát tiến độ GreenTech", "Dự án · GreenTech",
                "Sắp diễn ra", "Cập nhật tiến độ, rà soát rủi ro và thống nhất các đầu việc tiếp theo.",
                [new("Thời gian", "02/12/2026 · 09:00 - 09:45"), new("Địa điểm", "Phòng họp Sao Mai · Tầng 5"), new("Người tham dự", "Nguyễn Hoàng Yến, Trần Minh Phúc, Đặng Gia Hân")],
                [Complete, Cancel]),
            CreateAppointment(Guid.NewGuid(), "Phỏng vấn Product Designer", "Tuyển dụng · Product Designer",
                "Sắp diễn ra", "Phỏng vấn vòng chuyên môn với ứng viên cho vị trí Product Designer.",
                [new("Thời gian", "02/12/2026 · 14:00 - 14:45"), new("Địa điểm", "Họp trực tuyến"), new("Người tham dự", "Đặng Gia Hân, Phạm Quốc Bảo")],
                [Complete, Cancel]),
            CreateAppointment(Guid.NewGuid(), "Trao đổi giai đoạn 2", "Dự án · Nền tảng học tập số",
                "Đã xác nhận", "Thống nhất phạm vi công việc và kế hoạch triển khai giai đoạn 2.",
                [new("Thời gian", "03/12/2026 · 10:30 - 11:15"), new("Địa điểm", "Phòng họp Sao Mai · Tầng 3"), new("Người tham dự", "Nguyễn Hoàng Yến, Lê Minh Khang, Võ Ngọc Mai")],
                [Complete, Cancel]),
            CreateAppointment(Guid.NewGuid(), "Họp nhóm quản lý tuần", "Nội bộ · Quản lý",
                "Đã xác nhận", "Tổng hợp hoạt động tuần và kế hoạch ưu tiên cho tuần tiếp theo.",
                [new("Thời gian", "04/12/2026 · 15:00 - 16:00"), new("Địa điểm", "Phòng họp trực tuyến"), new("Người tham dự", "Nguyễn Hoàng Yến, Lê Minh Khang, Đặng Gia Hân")],
                [Complete, Cancel])
        };

        return departmentRole switch
        {
            StaffDepartmentRole.ProjectManagement => appointments.Where(appointment =>
                appointment.Subtitle.StartsWith("Dự án ·", StringComparison.Ordinal) ||
                appointment.Subtitle.StartsWith("Nội bộ ·", StringComparison.Ordinal)),
            StaffDepartmentRole.HumanResources => appointments.Where(appointment =>
                appointment.Subtitle.StartsWith("Tuyển dụng ·", StringComparison.Ordinal)),
            _ => throw new ArgumentOutOfRangeException(nameof(departmentRole), departmentRole, "Vai trò không có quyền quản lý lịch hẹn.")
        };
    }
}

