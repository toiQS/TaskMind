using System.Collections.ObjectModel;
using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.Models.Users;

public sealed record UserSkill(
    string Name,
    string Category,
    int Level,
    string ParentName = "")
{
    public bool IsLevelHidden { get; init; }
    public string LevelLabel => IsLevelHidden
        ? "Đang chờ đánh giá lại"
        : Level switch
        {
            1 => "Mới bắt đầu",
            2 => "Cơ bản",
            3 => "Trung cấp",
            4 => "Nâng cao",
            5 => "Chuyên gia",
            _ => "Chưa xác định"
        };
}

