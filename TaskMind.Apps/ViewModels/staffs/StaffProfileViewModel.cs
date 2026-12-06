using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Staffs;

public sealed class StaffProfileViewModel : ViewModelBase
{
    public StaffProfileViewModel(StaffUserContext? currentUser = null)
    {
        currentUser ??= new(
            "Nguyễn Hoàng Yến",
            "yen.nguyen@example.com",
            "Quản lý dự án",
            StaffPositionLevel.Manager,
            "Công ty GreenTech");
        Fields =
        [
            new("Họ và tên", currentUser.Name),
            new("Email", currentUser.Email),
            new("Chức danh", currentUser.PositionTitle),
            new("Cấp bậc", currentUser.PositionLevelLabel),
            new("Doanh nghiệp", currentUser.CompanyName),
            new("Trạng thái tài khoản", "Đang hoạt động")
        ];
    }

    public ObservableCollection<StaffProfileField> Fields { get; }
    public string DataNotice => "DỮ LIỆU MINH HỌA · TƯƠNG ỨNG HỒ SƠ CÁ NHÂN";
}
