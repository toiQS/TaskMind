using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Users;

public sealed class UserProfileViewModel : ViewModelBase
{
    public UserProfileViewModel()
    {
        SaveCommand = new RelayCommand(_ => _ = SaveAsync());
        _ = LoadAsync();
    }

    public RelayCommand SaveCommand { get; }
    public string StatusMessage { get; private set; } = "";
    public string FullName { get; set; } = "Nguyễn Minh Anh";
    public string Email { get; set; } = "minhanh@taskmind.vn";
    public string Phone { get; set; } = "0901 234 567";
    public string Address { get; set; } = "TP. Hồ Chí Minh";
    public string Headline { get; set; } = ".NET Developer";
    public string Summary { get; set; } = "Yêu thích phát triển phần mềm, có kinh nghiệm WPF, API và cơ sở dữ liệu.";

    public sealed record ProfileResponse(Guid UserId, string DisplayName, string Email, string Phone, string Headline, string Biography, string Location);

    private async Task LoadAsync()
    {
        var response = await ApiServices.Shared.GetAsync<ProfileResponse>("me/profile");
        if (!response.Succeeded || response.Data is null)
        {
            StatusMessage = response.Message;
            OnPropertyChanged(nameof(StatusMessage));
            return;
        }

        FullName = response.Data.DisplayName;
        Email = response.Data.Email;
        Phone = response.Data.Phone;
        Address = response.Data.Location;
        Headline = response.Data.Headline;
        Summary = response.Data.Biography;
        StatusMessage = "";
        OnPropertyChanged(nameof(FullName));
        OnPropertyChanged(nameof(Email));
        OnPropertyChanged(nameof(Phone));
        OnPropertyChanged(nameof(Address));
        OnPropertyChanged(nameof(Headline));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(StatusMessage));
    }

    private async Task SaveAsync()
    {
        var response = await ApiServices.Shared.PatchAsync<ProfileResponse>("me/profile", new
        {
            displayName = FullName,
            phone = Phone,
            headline = Headline,
            biography = Summary,
            location = Address
        });

        StatusMessage = response.Succeeded ? "Đã lưu thông tin hồ sơ." : response.Message;
        OnPropertyChanged(nameof(StatusMessage));
    }
}

