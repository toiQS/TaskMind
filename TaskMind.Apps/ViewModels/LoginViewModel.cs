using System.Windows;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels;

public sealed class LoginViewModel : ViewModelBase
{
    private string _email = string.Empty;
    private string _password = string.Empty;
    private bool _rememberMe;
    private string _statusMessage = string.Empty;

    public LoginViewModel()
    {
        LoginCommand = new RelayCommand(_ => Login());
        ForgotPasswordCommand = new RelayCommand(_ =>
            StatusMessage = "Chức năng khôi phục mật khẩu sẽ được bổ sung sau.");
        RegisterCommand = new RelayCommand(_ =>
            StatusMessage = "Chức năng đăng ký sẽ được bổ sung sau.");
    }

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public bool RememberMe
    {
        get => _rememberMe;
        set => SetProperty(ref _rememberMe, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public event EventHandler? LoginSucceeded;

    public RelayCommand LoginCommand { get; }
    public RelayCommand ForgotPasswordCommand { get; }
    public RelayCommand RegisterCommand { get; }

    private void Login()
    {
        //MessageBox.Show($"email: {Email}, password: {Password}");
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            StatusMessage = "Vui lòng nhập email và mật khẩu.";
            return;
        }

        Password = string.Empty;
        LoginSucceeded?.Invoke(this, EventArgs.Empty);
    }

}
