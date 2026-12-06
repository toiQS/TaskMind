using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels.Auths;

public enum AuthPage
{
    Login,
    Register,
    EmailVerification,
    PasswordResetRequest,
    PasswordResetConfirmation
}

public abstract class AuthViewModel : ViewModelBase
{
    private string _statusMessage = string.Empty;

    protected AuthViewModel(AuthModel model)
    {
        Model = model ?? throw new ArgumentNullException(nameof(model));
        BackToLoginCommand = new RelayCommand(_ => NavigateTo(AuthPage.Login));
    }

    protected AuthModel Model { get; }

    public string Email
    {
        get => Model.Email;
        set
        {
            if (Model.Email == value)
                return;
            Model.Email = value;
            OnPropertyChanged();
        }
    }

    public string Password
    {
        get => Model.Password;
        set
        {
            if (Model.Password == value)
                return;
            Model.Password = value;
            OnPropertyChanged();
        }
    }

    public bool RememberMe
    {
        get => Model.RememberMe;
        set
        {
            if (Model.RememberMe == value)
                return;
            Model.RememberMe = value;
            OnPropertyChanged();
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        protected set => SetProperty(ref _statusMessage, value);
    }

    public RelayCommand BackToLoginCommand { get; }

    public event Action<AuthPage>? NavigationRequested;

    protected void NavigateTo(AuthPage page) => NavigationRequested?.Invoke(page);
}
