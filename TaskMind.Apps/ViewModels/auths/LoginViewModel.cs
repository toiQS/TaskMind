using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Models.locals;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Auths;

public sealed class LoginViewModel : AuthViewModel
{
    private readonly AuthModel _model;
    private readonly LocalStorage<SettingLocalModel> _settingStorage;
    private readonly LocalStorage<AuthLocalModel> _savedAccountStorage;

    public LoginViewModel(AuthModel model)
        : this(
            model,
            new LocalStorage<SettingLocalModel>("settings.json"),
            new LocalStorage<AuthLocalModel>("auth.json"))
    {
    }

    public LoginViewModel(
        AuthModel model,
        LocalStorage<SettingLocalModel> settingStorage,
        LocalStorage<AuthLocalModel> savedAccountStorage) : base(model)
    {
        _model = model;
        _settingStorage = settingStorage ?? throw new ArgumentNullException(nameof(settingStorage));
        _savedAccountStorage = savedAccountStorage ?? throw new ArgumentNullException(nameof(savedAccountStorage));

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
        try
        {
            _settingStorage.Save(new SettingLocalModel { RememberMe = RememberMe });
            if (!RememberMe)
                _savedAccountStorage.Clear();
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or CryptographicException)
        {
            StatusMessage = $"Không thể lưu tùy chọn ghi nhớ đăng nhập: {exception.Message}";
            return;
        }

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

            string? credentialSaveWarning = null;
            if (RememberMe)
            {
                try
                {
                    _savedAccountStorage.Save(new AuthLocalModel
                    {
                        Email = Email.Trim(),
                        Password = Password
                    });
                }
                catch (Exception exception) when (
                    exception is IOException or UnauthorizedAccessException or CryptographicException or JsonException)
                {
                    credentialSaveWarning =
                        $"Đăng nhập thành công nhưng không thể lưu thông tin đăng nhập: {exception.Message}";
                }
            }

            if (result.Authentication is not null)
                TaskMindApiClient.Shared.SetSession(result.Authentication, _model.RememberMe);

            Password = string.Empty;
            StatusMessage = credentialSaveWarning ?? string.Empty;
            LoginSucceeded?.Invoke(result);
        }
        catch (Exception exception) when (
            exception is TaskMindApiException or HttpRequestException or TaskCanceledException or
                InvalidOperationException or IOException or UnauthorizedAccessException or
                CryptographicException or JsonException)
        {
            StatusMessage = $"Đăng nhập thất bại: {exception.Message}";
        }
    }

    private void LoadSavedAccount()
    {
        try
        {
            var settings = _settingStorage.Load();
            RememberMe = settings?.RememberMe == true;
            if (!RememberMe)
            {
                _savedAccountStorage.Clear();
                return;
            }

            var savedAccount = _savedAccountStorage.Load();
            if (savedAccount is null)
                return;
            if (string.IsNullOrWhiteSpace(savedAccount.Email) ||
                string.IsNullOrWhiteSpace(savedAccount.Password))
            {
                StatusMessage = "Thông tin đăng nhập đã lưu không đầy đủ; vui lòng nhập lại.";
                return;
            }

            Email = savedAccount.Email;
            Password = savedAccount.Password;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or CryptographicException or JsonException)
        {
            StatusMessage = $"Không thể khôi phục thông tin đăng nhập đã lưu: {exception.Message}";
        }
    }

}
