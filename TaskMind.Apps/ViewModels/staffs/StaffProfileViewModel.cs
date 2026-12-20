using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.IO;
using TaskMind.Apps.Models.Conversations;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.Services;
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
            new("Họ và tên", ""),
            new("Email", ""),
            new("Chức danh", ""),
            new("Cấp bậc", ""),
            new("Doanh nghiệp", ""),
            new("Trạng thái tài khoản", "Đang hoạt động")
        ];
        _ = LoadAsync(currentUser);
    }

    public ObservableCollection<StaffProfileField> Fields { get; }
    private string _dataNotice = "Đang tải hồ sơ từ API...";
    public string DataNotice
    {
        get => _dataNotice;
        private set => SetProperty(ref _dataNotice, value);
    }

    private async Task LoadAsync(StaffUserContext currentUser)
    {
        try
        {
            var response = await ApiServices.Shared.GetAsync<ProfileResponse>("me/profile");
            if (!response.Succeeded || response.Data is null)
            {
                DataNotice = response.Message;
                return;
            }

            Fields[0] = new("Họ và tên", response.Data.DisplayName);
            Fields[1] = new("Email", response.Data.Email);
            Fields[2] = new("Chức danh", response.Data.Headline);
            Fields[3] = new("Cấp bậc", currentUser.PositionLevelLabel);
            DataNotice = "Tên, email và chức danh được tải từ API; API hồ sơ không trả về tên doanh nghiệp.";
        }
        catch (HttpRequestException exception)
        {
            DataNotice = exception.Message;
        }
        catch (TaskCanceledException)
        {
            DataNotice = "Yêu cầu tải hồ sơ đã hết thời gian chờ.";
        }
    }

    public sealed record ProfileResponse(
        Guid UserId, string DisplayName, string Email, string Phone, string Headline, string Biography, string Location);
}
