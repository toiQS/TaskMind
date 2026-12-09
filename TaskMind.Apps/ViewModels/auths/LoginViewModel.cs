using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Models.locals;
using TaskMind.Apps.Utilities;
namespace TaskMind.Apps.ViewModels.Auths;

public sealed class LoginViewModel : AuthViewModel
{
    private readonly AuthModel _model;
    private readonly LocalStorage<AuthLocalModel> _authStorage = new("auth.json");
    private readonly LocalStorage<SettingLocalModel> _settingStorage = new("settings.json");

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
        {
            _authStorage.Save(new AuthLocalModel { Email = Email, Password = Password });
            _settingStorage.Save(new SettingLocalModel { RememberMe = true });
        }
            
        else
        {
            _settingStorage.Clear();
            _settingStorage.Save(new SettingLocalModel {RememberMe = false });
            _authStorage.Clear();
        }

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
        var settings = _settingStorage.Load();
        if (settings != null && settings.RememberMe)
        {
            RememberMe = true;
            var savedAccount = _authStorage.Load();
            if (savedAccount != null)
            {
                Email = savedAccount.Email;
                Password = savedAccount.Password;
            }
        }
    }

}
