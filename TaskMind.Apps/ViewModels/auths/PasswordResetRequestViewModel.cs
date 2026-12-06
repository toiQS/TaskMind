using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Auths;

public sealed class PasswordResetRequestViewModel : AuthViewModel
{
    public PasswordResetRequestViewModel(AuthModel model) : base(model)
    {
        RequestResetCommand = new RelayCommand(_ => RequestReset());
        ContinueToConfirmationCommand = new RelayCommand(_ => NavigateTo(AuthPage.PasswordResetConfirmation));
    }

    public RelayCommand RequestResetCommand { get; }
    public RelayCommand ContinueToConfirmationCommand { get; }

    private void RequestReset()
    {
        StatusMessage = string.IsNullOrWhiteSpace(Email)
            ? "Vui lòng nhập email."
            : "Giao diện yêu cầu đặt lại mật khẩu chưa được kết nối với API.";
    }
}
