using System.IO;
using System.Net.Http;
using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Models.locals;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Auths;

public sealed class LoginViewModel : AuthViewModel
{
    private readonly AuthModel _model;
    private readonly LocalStorage<SettingLocalModel> _settingStorage = new("settings.json");
    private readonly LocalStorage<AuthLocalModel> _legacyAuthStorage = new("auth.json");

    public LoginViewModel(AuthModel model) : base(model)
    {
        _model = model;
        _legacyAuthStorage.Clear();

        LoginCommand = new AsyncRelayCommand(LoginAsync);
        ForgotPasswordCommand = new RelayCommand(_ => NavigateTo(AuthPage.PasswordResetRequest));
        RegisterCommand = new RelayCommand(_ => NavigateTo(AuthPage.Register));
        LoadSavedAccount();
    }

    public event Action<TaskMindApiClient.LoginStepResponse>? LoginSucceeded;

    public AsyncRelayCommand LoginCommand { get; }
    public RelayCommand ForgotPasswordCommand { get; }
    public RelayCommand RegisterCommand { get; }

    public void ShowStatus(string message) => StatusMessage = message;

    private async Task LoginAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) && string.IsNullOrWhiteSpace(Password) && RememberMe)
        {
            try
            {
                var restoredSession = await TaskMindApiClient.Shared.TryRestoreSessionAsync();
                if (restoredSession is not null)
                {
                    LoginSucceeded?.Invoke(new TaskMindApiClient.LoginStepResponse(
                        restoredSession.AccountId,
                        false,
                        [],
                        null,
                        restoredSession));
                    return;
                }
            }
            catch (Exception exception) when (
                exception is TaskMindApiException or HttpRequestException or TaskCanceledException or
                    InvalidOperationException or IOException or System.Security.Cryptography.CryptographicException)
            {
                StatusMessage = $"Không thể khôi phục phiên đăng nhập: {exception.Message}";
                return;
            }
        }

        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            StatusMessage = "Vui lòng nhập email và mật khẩu.";
            return;
        }

        try
        {
            var result = await TaskMindApiClient.Shared.LoginAsync(Email.Trim(), Password);
            if (!result.RequiresRoleSelection && result.Authentication is null)
            {
                StatusMessage = "API đăng nhập không trả về thông tin phiên.";
                return;
            }

            if (result.Authentication is not null)
                TaskMindApiClient.Shared.SetSession(result.Authentication, _model.RememberMe);

            _settingStorage.Save(new SettingLocalModel { RememberMe = _model.RememberMe });
            Password = string.Empty;
            StatusMessage = string.Empty;
            LoginSucceeded?.Invoke(result);
        }
        catch (Exception exception) when (
            exception is TaskMindApiException or HttpRequestException or TaskCanceledException or
                InvalidOperationException or IOException or System.Security.Cryptography.CryptographicException)
        {
            StatusMessage = $"Đăng nhập thất bại: {exception.Message}";
        }
    }

    private void LoadSavedAccount()
    {
        var settings = _settingStorage.Load();
        RememberMe = settings?.RememberMe == true;
    }

}
