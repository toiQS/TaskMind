using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Auths;

public sealed class EmailVerificationViewModel : AuthViewModel
{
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
        StatusMessage = string.IsNullOrWhiteSpace(Email)
            ? "Vui lòng nhập email."
            : "Giao diện gửi yêu cầu xác minh chưa được kết nối với API.";
    }

    private void ConfirmVerification()
    {
        StatusMessage = string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(VerificationToken)
            ? "Vui lòng nhập email và mã xác minh."
            : "Giao diện xác minh email chưa được kết nối với API.";
    }
}
