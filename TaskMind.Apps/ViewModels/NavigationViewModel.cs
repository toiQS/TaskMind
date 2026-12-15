using System.IO;
using System.Net.Http;
using System.Windows.Input;
using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.locals;
using TaskMind.Apps.Services;
using TaskMind.Apps.Utilities;
using TaskMind.Apps.ViewModels.Admins;
using TaskMind.Apps.ViewModels.Auths;
using TaskMind.Apps.ViewModels.Companies;
using TaskMind.Apps.ViewModels.Schools;
using TaskMind.Apps.ViewModels.Staffs;
using TaskMind.Apps.ViewModels.Students;
using TaskMind.Apps.ViewModels.Teachers;
using TaskMind.Apps.ViewModels.Users;

namespace TaskMind.Apps.ViewModels
{
    public sealed class NavigationViewModel : ViewModelBase
    {
        public string _appPath { get; private set; }
        private object _currentView;
        private readonly Stack<object> _history = new();
        private readonly AuthModel _authModel = new();
        public NavigationViewModel()
        {
            //var selectrole = new RoleSelectionViewModel();
            //selectrole.RoleSelected += role =>
            //    NavigateTo(CreateDashboard(role.Value));
            //_currentView = selectrole;


            var loginViewModel = CreateLoginViewModel();
            loginViewModel.NavigationRequested += NavigateAuth;
            loginViewModel.LoginSucceeded += HandleLoginSucceeded;

            _currentView = loginViewModel;
            GoBackCommand = new RelayCommand(_ => GoBack(), _ => CanGoBack);

        }

        public object CurrentView
        {
            get => _currentView;
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                if (ReferenceEquals(_currentView, value))
                    return;

                _history.Push(_currentView);
                _currentView = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CanGoBack));
                CommandManager.InvalidateRequerySuggested();
            }
        }

        public RelayCommand GoBackCommand { get; }

        public bool CanGoBack => _history.Count > 0;

        public void NavigateTo(object viewModel)
        {
            ArgumentNullException.ThrowIfNull(viewModel);
            CurrentView = viewModel;
        }

        public void ResetTo(object viewModel)
        {
            ArgumentNullException.ThrowIfNull(viewModel);
            _history.Clear();
            _currentView = viewModel;
            OnPropertyChanged(nameof(CurrentView));
            OnPropertyChanged(nameof(CanGoBack));
            CommandManager.InvalidateRequerySuggested();
        }

        private RoleDashboardViewModel CreateDashboard(TaskMindApiClient.LoginResultResponse authentication)
        {
            RoleDashboardViewModel dashboard = authentication.Role switch
            {
                "Admin" => new AdminDashboardViewModel(),
                "AdminCompany" => new CompanyDashboardViewModel(
                    authentication.AccountId,
                    RequireOrganizationId(authentication)),
                "AdminSchool" => new SchoolDashboardViewModel(
                    authentication.AccountId,
                    RequireOrganizationId(authentication)),
                "Staff" => new StaffDashboardViewModel(RequireOrganizationId(authentication)),
                "Teacher" => new TeacherDashboardViewModel(
                    authentication.AccountId,
                    RequireOrganizationId(authentication)),
                "Student" => new StudentDashboardViewModel(),
                "User" => new UserDashboardViewModel(),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(authentication), authentication.Role, "Vai trò không được hỗ trợ.")
            };

            dashboard.SwitchRoleRequested += LogoutAsync;
            dashboard.LogoutRequested += LogoutAsync;
            return dashboard;
        }

        private void HandleLoginSucceeded(TaskMindApiClient.LoginStepResponse login)
        {
            CompanyStudentNominationStore.ResetPreviewSession();
            if (login.RequiresRoleSelection)
            {
                var selectionToken = login.SelectionToken ??
                    throw new InvalidOperationException("API yêu cầu chọn vai trò nhưng không trả về selection token.");
                var roleSelectionViewModel = new RoleSelectionViewModel(
                    login.AvailableRoles,
                    role => TaskMindApiClient.Shared.SelectRoleAsync(selectionToken, role),
                    _authModel.RememberMe);
                roleSelectionViewModel.AuthenticationSelected += (authentication, _) =>
                    ResetTo(CreateDashboard(authentication));
                ResetTo(roleSelectionViewModel);
            }
            else
            {
                var authentication = login.Authentication ??
                    throw new InvalidOperationException("API đăng nhập thành công nhưng thiếu thông tin phiên.");
                ResetTo(CreateDashboard(authentication));
            }
        }

        private static Guid RequireOrganizationId(TaskMindApiClient.LoginResultResponse authentication) =>
            authentication.OrganizationId is { } organizationId && organizationId != Guid.Empty
                ? organizationId
                : throw new InvalidOperationException(
                    $"API đăng nhập không trả về OrganizationId cho vai trò {authentication.Role}.");

        private async Task LogoutAsync()
        {
            string? logoutError = null;
            try
            {
                await TaskMindApiClient.Shared.LogoutAsync();
            }
            catch (Exception exception) when (
                exception is TaskMindApiException or HttpRequestException or TaskCanceledException or
                    InvalidOperationException or IOException or System.Security.Cryptography.CryptographicException)
            {
                logoutError = $"Đã xóa phiên đăng nhập trên ứng dụng nhưng không thể xác nhận đăng xuất trên máy chủ: {exception.Message}";
            }
            finally
            {
                CompanyStudentNominationStore.ResetPreviewSession();
                var loginViewModel = CreateLoginViewModel();
                ResetTo(loginViewModel);
                if (logoutError is not null)
                    loginViewModel.ShowStatus(logoutError);
            }
        }

        private LoginViewModel CreateLoginViewModel()
        {
            var loginViewModel = new LoginViewModel(_authModel);
            loginViewModel.NavigationRequested += NavigateAuth;
            loginViewModel.LoginSucceeded += HandleLoginSucceeded;
            return loginViewModel;
        }

        private void NavigateAuth(AuthPage page)
        {
            if (page == AuthPage.Login)
            {
                NavigateTo(CreateLoginViewModel());
                return;
            }

            AuthViewModel viewModel = page switch
            {
                AuthPage.Register => new RegisterViewModel(_authModel),
                AuthPage.EmailVerification => new EmailVerificationViewModel(_authModel),
                AuthPage.PasswordResetRequest => new PasswordResetRequestViewModel(_authModel),
                AuthPage.PasswordResetConfirmation => new PasswordResetConfirmationViewModel(_authModel),
                _ => throw new ArgumentOutOfRangeException(nameof(page), page, "Trang xác thực không được hỗ trợ.")
            };

            viewModel.NavigationRequested += NavigateAuth;
            NavigateTo(viewModel);
        }

        private void GoBack()
        {
            if (!_history.TryPop(out var previousView) || previousView is null)
                return;

            _currentView = previousView;
            OnPropertyChanged(nameof(CurrentView));
            OnPropertyChanged(nameof(CanGoBack));
            CommandManager.InvalidateRequerySuggested();
        }


    }
}
