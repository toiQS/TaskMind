using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Utilities;
namespace TaskMind.Apps.ViewModels.Auths;

public sealed class LoginViewModel : AuthViewModel
{
    private readonly AuthModel _model;

    public LoginViewModel(AuthModel model) : base(model)
    {
        _model = model;

        LoginCommand = new RelayCommand(_ => Login());
        ForgotPasswordCommand = new RelayCommand(_ => NavigateTo(AuthPage.PasswordResetRequest));
        RegisterCommand = new RelayCommand(_ => NavigateTo(AuthPage.Register));
    }

    public event EventHandler? LoginSucceeded;

    public RelayCommand LoginCommand { get; }
    public RelayCommand ForgotPasswordCommand { get; }
    public RelayCommand RegisterCommand { get; }

    private void Login()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            StatusMessage = "Vui lòng nhập email và mật khẩu.";
            return;
        }

        // TODO: gọi service xác thực thật, chỉ tiếp tục khi thành công.

        Password = string.Empty;
        LoginSucceeded?.Invoke(this, EventArgs.Empty);
    }
}
