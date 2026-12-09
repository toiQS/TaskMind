using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using System.Windows.Input;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Schools;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Schools;

public sealed class SchoolDepartmentsViewModel : SchoolEditableManagementViewModel
{
    public SchoolDepartmentsViewModel() : base(
        "Quản lý phòng ban",
        "Tổ chức các đơn vị và đầu mối phụ trách trong nhà trường.",
        [
            new(Guid.NewGuid(), "Phòng Đào tạo", "Quản lý kế hoạch và chương trình đào tạo.", teachers:
                ["Nguyễn Thu Hà · Toán học", "Trần Minh Quân · Vật lý"]),
            new(Guid.NewGuid(), "Phòng Công nghệ", "Hỗ trợ nền tảng và thiết bị học tập.", teachers:
                ["Lê Quốc Long · Công nghệ thông tin", "Phạm Ngọc Mai · Khoa học dữ liệu"]),
            new(Guid.NewGuid(), "Phòng Công tác học viên", "Hỗ trợ và theo dõi học viên.", teachers:
                ["Võ Thanh Tâm · Công tác học viên"])
        ])
    {
        InitializeEditState();
    }
}

