using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Auths;

public sealed class RegisterViewModel : AuthViewModel
{
    public RegisterViewModel(AuthModel model) : base(model)
    {
        RegisterCommand = new RelayCommand(_ => Register());
        VerifyEmailCommand = new RelayCommand(_ => NavigateTo(AuthPage.EmailVerification));
    }

    public string CitizenId
    {
        get => Model.CitizenId;
        set
        {
            if (Model.CitizenId == value)
                return;
            Model.CitizenId = value;
            OnPropertyChanged();
        }
    }

    public RelayCommand RegisterCommand { get; }
    public RelayCommand VerifyEmailCommand { get; }

    private void Register()
    {
        if (string.IsNullOrWhiteSpace(Email)
            || string.IsNullOrWhiteSpace(Password)
            || string.IsNullOrWhiteSpace(CitizenId))
        {
            StatusMessage = "Vui lòng nhập email, mật khẩu và số định danh.";
            return;
        }

        StatusMessage = "Giao diện đăng ký chưa được kết nối với API.";
    }
}
