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
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Headline { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;

    public sealed record ProfileResponse(Guid UserId, string DisplayName, string Email, string Phone, string Headline, string Biography, string Location);

    private async Task LoadAsync()
    {
        try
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
        catch (HttpRequestException exception)
        {
            StatusMessage = exception.Message;
            OnPropertyChanged(nameof(StatusMessage));
        }
        catch (TaskCanceledException)
        {
            StatusMessage = "Yêu cầu tải hồ sơ đã hết thời gian chờ.";
            OnPropertyChanged(nameof(StatusMessage));
        }
    }

    private async Task SaveAsync()
    {
        try
        {
            var response = await ApiServices.Shared.PatchAsync<ProfileResponse>("me/profile", new
            {
                displayName = FullName,
                phone = Phone,
                biography = Summary,
                location = Address
            });

            StatusMessage = response.Succeeded
                ? "Đã lưu hồ sơ. API hiện không lưu trường chức danh."
                : response.Message;
        }
        catch (HttpRequestException exception)
        {
            StatusMessage = exception.Message;
        }
        catch (TaskCanceledException)
        {
            StatusMessage = "Yêu cầu lưu hồ sơ đã hết thời gian chờ.";
        }
        OnPropertyChanged(nameof(StatusMessage));
    }
}

