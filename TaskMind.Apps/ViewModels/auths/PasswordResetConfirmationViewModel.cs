using System.Net.Http;
using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Auths;

public sealed class PasswordResetConfirmationViewModel : AuthViewModel
{
    private readonly AuthServices _authServices = new();
    public PasswordResetConfirmationViewModel(AuthModel model) : base(model)
    {
        ConfirmResetCommand = new RelayCommand(_ => ConfirmReset());
    }

    public string ResetToken
    {
        get => Model.PasswordResetToken;
        set
        {
            if (Model.PasswordResetToken == value)
                return;
            Model.PasswordResetToken = value;
            OnPropertyChanged();
        }
    }

    public string NewPassword
    {
        get => Model.NewPassword;
        set
        {
            if (Model.NewPassword == value)
                return;
            Model.NewPassword = value;
            OnPropertyChanged();
        }
    }

    public RelayCommand ConfirmResetCommand { get; }

    private void ConfirmReset()
    {
        if (string.IsNullOrWhiteSpace(Email)
            || string.IsNullOrWhiteSpace(ResetToken)
            || string.IsNullOrWhiteSpace(NewPassword))
        {
            StatusMessage = "Vui lòng nhập email, mã đặt lại và mật khẩu mới.";
            return;
        }

        _ = ConfirmResetAsync();
    }

    private async Task ConfirmResetAsync()
    {
        try
        {
            await _authServices.ConfirmPasswordResetAsync(Email, ResetToken, NewPassword);
            StatusMessage = "Đặt lại mật khẩu thành công.";
            NewPassword = string.Empty;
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
