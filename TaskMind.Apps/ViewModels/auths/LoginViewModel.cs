using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Models.locals;
using TaskMind.Apps.Utilities;
namespace TaskMind.Apps.ViewModels.Auths;

public sealed class LoginViewModel : AuthViewModel
{
    private readonly AuthModel _model;
    private readonly LocalStorage<AuthLocalModel> _authStorage = new("auth.json");

    public LoginViewModel(AuthModel model) : base(model)
    {
        _model = model;

        LoginCommand = new RelayCommand(_ => Login());
        ForgotPasswordCommand = new RelayCommand(_ => NavigateTo(AuthPage.PasswordResetRequest));
        RegisterCommand = new RelayCommand(_ => NavigateTo(AuthPage.Register));
        LoadSavedAccount();
    }

    public event EventHandler? LoginSucceeded;

    public RelayCommand LoginCommand { get; }
    public RelayCommand ForgotPasswordCommand { get; }
    public RelayCommand RegisterCommand { get; }

    private void Login()
    {
        if (_model.RememberMe)
            _authStorage.Save(new AuthLocalModel { Email = Email, Password = Password });
        else
            _authStorage.Clear();

        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            StatusMessage = "Vui lòng nhập email và mật khẩu.";
            return;
        }

        // TODO: gọi service xác thực thật, chỉ tiếp tục khi thành công.

        Password = string.Empty;
        LoginSucceeded?.Invoke(this, EventArgs.Empty);
    }
    private void LoadSavedAccount()
    {
        var savedAccount = _authStorage.Load();
        if (savedAccount != null)
        {
            Email = savedAccount.Email;
            Password = savedAccount.Password;
        }
    }

}
