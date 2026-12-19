using System.Net.Http;
using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Auths;

public sealed class EmailVerificationViewModel : AuthViewModel
{
    private readonly AuthServices _authServices = new();
    public EmailVerificationViewModel(AuthModel model) : base(model)
    {
        RequestVerificationCommand = new RelayCommand(_ => RequestVerification());
        ConfirmVerificationCommand = new RelayCommand(_ => ConfirmVerification());
    }

    public string VerificationToken
    {
        get => Model.EmailVerificationToken;
        set
        {
            if (Model.EmailVerificationToken == value)
                return;
            Model.EmailVerificationToken = value;
            OnPropertyChanged();
        }
    }

    public RelayCommand RequestVerificationCommand { get; }
    public RelayCommand ConfirmVerificationCommand { get; }

    private void RequestVerification()
    {
        if (string.IsNullOrWhiteSpace(Email))
        {
            StatusMessage = "Vui lòng nhập email.";
            return;
        }

        _ = RequestVerificationAsync();
    }

    private void ConfirmVerification()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(VerificationToken))
        {
            StatusMessage = "Vui lòng nhập email và mã xác minh.";
            return;
        }

        _ = ConfirmVerificationAsync();
    }

    private async Task RequestVerificationAsync()
    {
        try
        {
            await _authServices.RequestEmailVerificationAsync(Email);
            StatusMessage = "Đã gửi yêu cầu xác minh email.";
        }
        catch (HttpRequestException)
        {
            StatusMessage = "Không thể kết nối máy chủ API.";
        }
        catch (AuthServices.ApiException exception)
        {
            StatusMessage = exception.Message;
        }
    }

    private async Task ConfirmVerificationAsync()
    {
        try
        {
            await _authServices.ConfirmEmailVerificationAsync(Email, VerificationToken);
            StatusMessage = "Xác minh email thành công.";
        }
        catch (HttpRequestException)
        {
            StatusMessage = "Không thể kết nối máy chủ API.";
        }
        catch (AuthServices.ApiException exception)
        {
            StatusMessage = exception.Message;
        }
    }
}
