using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserProfileViewModel : ViewModelBase
{
    public string FullName { get; set; } = "Nguyễn Minh Anh";
    public string Email { get; set; } = "minhanh@taskmind.vn";
    public string Phone { get; set; } = "0901 234 567";
    public string Address { get; set; } = "TP. Hồ Chí Minh";
    public string Headline { get; set; } = ".NET Developer";
    public string Summary { get; set; } = "Yêu thích phát triển phần mềm, có kinh nghiệm WPF, API và cơ sở dữ liệu.";
}

