using TaskMind.Apps.Models.auths;
using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Auths;

public sealed class LoginViewModel : AuthViewModel
{
    private readonly AuthModel _model;
    private readonly SessionStore _sessionStore;

    public LoginViewModel(AuthModel model, SessionStore sessionStore) : base(model)
    {
        _model = model;
        _sessionStore = sessionStore;

        LoginCommand = new RelayCommand(_ => Login());
        ForgotPasswordCommand = new RelayCommand(_ => NavigateTo(AuthPage.PasswordResetRequest));
        RegisterCommand = new RelayCommand(_ => NavigateTo(AuthPage.Register));

        LoadSavedSession();
    }

    public event EventHandler? LoginSucceeded;

    public RelayCommand LoginCommand { get; }
    public RelayCommand ForgotPasswordCommand { get; }
    public RelayCommand RegisterCommand { get; }

    private void LoadSavedSession()
    {
        var saved = _sessionStore.Load();
        if (saved is null) return;

        Email = saved.Email;
        Password = saved.Secret;
        _model.RememberMe = true;
    }

    private void Login()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            StatusMessage = "Vui lòng nhập email và mật khẩu.";
            return;
        }

        // TODO: gọi service xác thực thật, chỉ tiếp tục khi thành công.

        if (_model.RememberMe)
            _sessionStore.Save(new SavedSessionModel { Email = Email, Secret = Password });
        else
            _sessionStore.Clear();

        Password = string.Empty;
        LoginSucceeded?.Invoke(this, EventArgs.Empty);
    }
}
