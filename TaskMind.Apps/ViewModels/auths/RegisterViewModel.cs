using System.Net.Http;
using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Auths;

public sealed class RegisterViewModel : AuthViewModel
{
    private readonly AuthServices _authServices = new();
    public RegisterViewModel(AuthModel model) : base(model)
    {
        RegisterCommand = new RelayCommand(_ => Register());
        VerifyEmailCommand = new RelayCommand(_ => NavigateTo(AuthPage.EmailVerification));
    }

    public string CitizenId
    {
        get => Model.CitizenId;
        set
        {
            if (Model.CitizenId == value)
                return;
            Model.CitizenId = value;
            OnPropertyChanged();
        }
    }

    public RelayCommand RegisterCommand { get; }
    public RelayCommand VerifyEmailCommand { get; }

    private void Register()
    {
        if (string.IsNullOrWhiteSpace(Email)
            || string.IsNullOrWhiteSpace(Password)
            || string.IsNullOrWhiteSpace(CitizenId))
        {
            StatusMessage = "Vui lòng nhập email, mật khẩu và số định danh.";
            return;
        }

        _ = RegisterAsync();
    }

    private async Task RegisterAsync()
    {
        StatusMessage = "Đang tạo tài khoản...";
        try
        {
            var account = await _authServices.RegisterAsync(Email, Password, CitizenId, Email);
            StatusMessage = $"Đã tạo tài khoản {account.Email}. Vui lòng xác minh email.";
            Password = string.Empty;
        }
        catch (HttpRequestException)
        {
            StatusMessage = "Không thể kết nối máy chủ API.";
        }
        catch (AuthServices.ApiException exception)
        {
            StatusMessage = exception.Message;
        }
    }
}
