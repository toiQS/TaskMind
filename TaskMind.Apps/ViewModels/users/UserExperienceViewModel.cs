using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserExperienceViewModel : ViewModelBase
{
    public UserExperienceViewModel()
    {
        Experiences =
        [
            new("Quá trình đào tạo", "Trường Công nghệ TaskMind", "Học viên CNTT", "09/2023", "06/2026",
                "Học lập trình, cơ sở dữ liệu, thiết kế phần mềm và thực hành dự án.", true),
            new("Thực tập sinh .NET", "GreenTech", "Thực tập sinh", "01/2026", "06/2026",
                "Phát triển API, viết kiểm thử và hỗ trợ bảo trì hệ thống.", false),
            new("Junior Developer", "TaskMind Studio", "Nhân viên bán thời gian", "07/2026", "nay",
                "Xây dựng ứng dụng WPF, tối ưu nghiệp vụ và phối hợp thành viên.", false)
        ];
    }

    public ObservableCollection<UserExperience> Experiences { get; }
}

