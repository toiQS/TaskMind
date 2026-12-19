using System.Net.Http;
using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Auths;

public sealed class PasswordResetRequestViewModel : AuthViewModel
{
    private readonly AuthServices _authServices = new();
    public PasswordResetRequestViewModel(AuthModel model) : base(model)
    {
        RequestResetCommand = new RelayCommand(_ => RequestReset());
        ContinueToConfirmationCommand = new RelayCommand(_ => NavigateTo(AuthPage.PasswordResetConfirmation));
    }

    public RelayCommand RequestResetCommand { get; }
    public RelayCommand ContinueToConfirmationCommand { get; }

    private void RequestReset()
    {
        if (string.IsNullOrWhiteSpace(Email))
        {
            StatusMessage = "Vui lòng nhập email.";
            return;
        }

        _ = RequestResetAsync();
    }

    private async Task RequestResetAsync()
    {
        try
        {
            await _authServices.RequestPasswordResetAsync(Email);
            StatusMessage = "Đã gửi yêu cầu đặt lại mật khẩu.";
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
