using System.Net.Http;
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
    private readonly UserApiService _api = UserApiService.Shared;
    private string _firstName = string.Empty;
    private string _lastName = string.Empty;
    private string _fullName = string.Empty;
    private string _email = string.Empty;
    private string _phone = string.Empty;
    private string _address = string.Empty;
    private string _headline = string.Empty;
    private string _summary = string.Empty;
    private string _street = string.Empty;
    private string _city = string.Empty;
    private string _country = string.Empty;
    private string _status = "Đang tải hồ sơ...";

    public UserProfileViewModel()
    {
        SaveCommand = new AsyncRelayCommand(SaveAsync, () => !IsSaving);
        _ = LoadAsync();
    }

    public AsyncRelayCommand SaveCommand { get; }
    public bool IsSaving { get; private set; }
    public string Status
    {
        get => _status;
        private set => SetProperty(ref _status, value);
    }

    public string FullName { get => _fullName; set => SetProperty(ref _fullName, value); }
    public string Email { get => _email; set => SetProperty(ref _email, value); }
    public string Phone { get => _phone; set => SetProperty(ref _phone, value); }
    public string Address { get => _address; set => SetProperty(ref _address, value); }
    public string Headline { get => _headline; set => SetProperty(ref _headline, value); }
    public string Summary { get => _summary; set => SetProperty(ref _summary, value); }

    private async Task LoadAsync()
    {
        try
        {
            var profile = await _api.GetMyProfileAsync();
            _firstName = profile.FirstName;
            _lastName = profile.LastName;
            FullName = profile.FullName;
            Email = profile.Email;
            Phone = profile.PhoneNumber;
            _street = profile.Address.Street;
            _city = profile.Address.City;
            _country = profile.Address.Country;
            Address = string.Join(", ", new[] { _street, _city, _country }
                .Where(value => !string.IsNullOrWhiteSpace(value)));
            Headline = profile.NickName;
            Summary = profile.Bio;
            Status = "Đã tải hồ sơ từ TaskMind.";
        }
        catch (TaskMindApiException exception)
        {
            Status = $"Không thể tải hồ sơ: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            Status = $"Không thể kết nối để tải hồ sơ: {exception.Message}";
        }
    }

    private async Task SaveAsync()
    {
        IsSaving = true;
        OnPropertyChanged(nameof(IsSaving));
        try
        {
            var nameParts = FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (nameParts.Length < 2)
            {
                Status = "Họ và tên cần có cả tên và họ.";
                return;
            }

            var address = Address.Trim();
            var addressUnchanged = string.Equals(
                address,
                string.Join(", ", new[] { _street, _city, _country }
                    .Where(value => !string.IsNullOrWhiteSpace(value))),
                StringComparison.Ordinal);
            var request = new UserApiService.UpdateUserProfileRequest(
                string.Join(' ', nameParts[..^1]),
                nameParts[^1],
                Headline,
                Summary,
                Phone,
                addressUnchanged ? _street : string.Empty,
                addressUnchanged ? _city : address,
                addressUnchanged ? _country : string.Empty);
            await _api.UpdateMyProfileAsync(request);
            _firstName = request.FirstName ?? _firstName;
            _lastName = request.LastName ?? _lastName;
            _street = request.Street ?? _street;
            _city = request.City ?? _city;
            _country = request.Country ?? _country;
            Email = (await _api.GetMyProfileAsync()).Email;
            Status = "Đã lưu hồ sơ. Email được quản lý riêng và không thể thay đổi tại đây.";
        }
        catch (TaskMindApiException exception)
        {
            Status = $"Không thể lưu hồ sơ: {exception.Message}";
        }
        catch (HttpRequestException exception)
        {
            Status = $"Không thể kết nối để lưu hồ sơ: {exception.Message}";
        }
        finally
        {
            IsSaving = false;
            OnPropertyChanged(nameof(IsSaving));
        }
    }
}

