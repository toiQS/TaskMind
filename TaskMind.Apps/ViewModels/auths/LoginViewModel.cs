using System.Net.Http;
using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Models.locals;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;
namespace TaskMind.Apps.ViewModels.Auths;

public sealed class LoginViewModel : AuthViewModel
{
    private readonly AuthModel _model;
    private readonly AuthServices _authServices = new();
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

    public event EventHandler<LoginStepCompletedEventArgs>? LoginSucceeded;

    public sealed class LoginStepCompletedEventArgs : EventArgs
    {
        public LoginStepCompletedEventArgs(AuthServices.LoginStepResponse step)
        {
            Step = step;
        }

        public AuthServices.LoginStepResponse Step { get; }
    }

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

        _ = LoginAsync();
    }
    private async Task LoginAsync()
    {
        StatusMessage = "Đang đăng nhập...";

        try
        {
            var result = await _authServices.LoginAsync(Email, Password, RememberMe);
            if (result.Authentication is not null)
            {
                _authServices.SetBearerToken(result.Authentication.AccessToken);
                ApiServices.SetOrganizationId(result.Authentication.OrganizationId);
                SaveLoginPreference();
                Password = string.Empty;
                StatusMessage = string.Empty;
                LoginSucceeded?.Invoke(this, new LoginStepCompletedEventArgs(result));
                return;
            }

            Password = string.Empty;
            StatusMessage = "Tài khoản cần chọn vai trò đăng nhập.";
            LoginSucceeded?.Invoke(this, new LoginStepCompletedEventArgs(result));
        }
        catch (HttpRequestException)
        {
            StatusMessage = "Không thể kết nối máy chủ API.";
        }
        catch (AuthServices.ApiException exception)
        {
            StatusMessage = exception.Message;
        }
        catch (TaskCanceledException)
        {
            StatusMessage = "Yêu cầu đăng nhập đã hết thời gian.";
        }
    }

    private void SaveLoginPreference()
    {
        if (RememberMe)
        {
            _authStorage.Save(new AuthLocalModel { Email = Email, Password = Password });
            _settingStorage.Save(new SettingLocalModel { RememberMe = true });
        }
        else
        {
            _settingStorage.Clear();
            _settingStorage.Save(new SettingLocalModel { RememberMe = false });
            _authStorage.Clear();
        }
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
