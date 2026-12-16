using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Companies;

public sealed class CompanyStaffViewModel : CompanyManagementViewModel
{
    public CompanyStaffViewModel(bool canManageStaff = true) : base(
        "Nhân sự",
        "Xem hồ sơ thành viên và quản lý trạng thái nhân sự trong doanh nghiệp.",
        [
            new(Guid.NewGuid(), "Nguyễn Hoàng Yến", "Quản lý dự án · yen.nguyen@saomai.vn",
                "Đang hoạt động", "Thành viên phụ trách điều phối các dự án nội bộ.",
                "Y",
                [new("Vai trò", "Quản lý dự án"), new("Email", "yen.nguyen@saomai.vn"), new("Ngày tham gia", "12/04/2025")],
                canManageStaff
                    ? [new("Deactivate", "Ngừng hoạt động", "Ngừng hoạt động tài khoản nhân sự này?", true)]
                    : []),
            new(Guid.NewGuid(), "Lê Minh Khang", "Kỹ sư phần mềm · khang.le@saomai.vn",
                "Đang hoạt động", "Thành viên nhóm phát triển nền tảng học tập số.",
                "K",
                [new("Vai trò", "Kỹ sư phần mềm"), new("Email", "khang.le@saomai.vn"), new("Ngày tham gia", "03/06/2025")],
                canManageStaff
                    ? [new("Deactivate", "Ngừng hoạt động", "Ngừng hoạt động tài khoản nhân sự này?", true)]
                    : []),
            new(Guid.NewGuid(), "Phạm Quốc Bảo", "Thiết kế sản phẩm · bao.pham@saomai.vn",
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
