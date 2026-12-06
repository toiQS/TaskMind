using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Auths;

public sealed class PasswordResetConfirmationViewModel : AuthViewModel
{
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
        StatusMessage = string.IsNullOrWhiteSpace(Email)
            || string.IsNullOrWhiteSpace(ResetToken)
            || string.IsNullOrWhiteSpace(NewPassword)
            ? "Vui lòng nhập email, mã đặt lại và mật khẩu mới."
            : "Giao diện xác nhận đặt lại mật khẩu chưa được kết nối với API.";
    }
}
