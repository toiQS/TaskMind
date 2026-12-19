using System.Net.Http;
using System.Windows.Input;
using TaskMind.Apps.Models.Auths;
using TaskMind.Apps.Models.Companies;
using TaskMind.Apps.Models.Staffs;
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
            loginViewModel.LoginSucceeded += (_, eventArgs) =>
                HandleLoginResult(eventArgs.Step);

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

        private RoleDashboardViewModel CreateDashboard(
            string role, string? departmentRole = null, bool? canManageRecruitment = null)
        {
            RoleDashboardViewModel dashboard = role switch
            {
                "Admin" => new AdminDashboardViewModel(),
                "AdminCompany" => new CompanyDashboardViewModel(),
                "AdminSchool" => new SchoolDashboardViewModel(),
                "Staff" => CreateStaffDashboard(departmentRole, canManageRecruitment),
                "StaffPM" => new StaffDashboardViewModel(
                    StaffPositionLevel.Manager,
                    departmentRole: StaffDepartmentRole.ProjectManagement),
                "StaffHR" => new StaffDashboardViewModel(
                    StaffPositionLevel.Manager,
                    departmentRole: StaffDepartmentRole.HumanResources),
                "StaffManager" => new StaffDashboardViewModel(
                    StaffPositionLevel.Manager,
                    departmentRole: StaffDepartmentRole.HumanResources),
                "Trainer" => new StaffDashboardViewModel(
                    departmentRole: StaffDepartmentRole.Trainer),
                "Teacher" => new TeacherDashboardViewModel(),
                "Student" => new StudentDashboardViewModel(),
                "User" => new UserDashboardViewModel(),
                _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Vai trò không được hỗ trợ.")
            };

            _ = dashboard.LoadDashboardAsync(role);
            _ = dashboard.LoadDashboardAsync(role);
            dashboard.SwitchRoleRequested += () => ShowRoleSelection(resetHistory: true);
            dashboard.LogoutRequested += Logout;
            return dashboard;
        }

        private void HandleLoginResult(AuthServices.LoginStepResponse step)
        {
            if (step.Authentication is not null)
            {
                NavigateTo(CreateDashboard(
                    step.Authentication.Role,
                    step.Authentication.DepartmentRole,
                    step.Authentication.CanManageRecruitment));
                return;
            }

            ShowRoleSelection(resetHistory: false, step.AvailableRoles, step.SelectionToken);
        }

        private void ShowRoleSelection(bool resetHistory = false, IEnumerable<string>? availableRoles = null, string? selectionToken = null)
        {
            CompanyStudentNominationStore.ResetPreviewSession();
            var roleSelectionViewModel = new RoleSelectionViewModel(availableRoles, selectionToken);
            roleSelectionViewModel.RoleSelected += (role, authentication) =>
                NavigateTo(CreateDashboard(
                    authentication?.Role ?? role.Value,
                    authentication?.DepartmentRole,
                    authentication?.CanManageRecruitment));

            if (resetHistory)
                ResetTo(roleSelectionViewModel);
            else
                NavigateTo(roleSelectionViewModel);
        }

        private void Logout()
        {
            _ = LogoutAsync();
        }

        private static StaffDashboardViewModel CreateStaffDashboard(
            string? departmentRole, bool? canManageRecruitment)
        {
            var role = departmentRole switch
            {
                nameof(StaffDepartmentRole.ProjectManagement) => StaffDepartmentRole.ProjectManagement,
                nameof(StaffDepartmentRole.HumanResources) => StaffDepartmentRole.HumanResources,
                nameof(StaffDepartmentRole.Trainer) => StaffDepartmentRole.Trainer,
                _ => StaffDepartmentRole.Employee
            };
            var positionLevel = role is StaffDepartmentRole.ProjectManagement or StaffDepartmentRole.HumanResources
                ? StaffPositionLevel.Manager
                : StaffPositionLevel.Staff;
            return new StaffDashboardViewModel(
                positionLevel,
                departmentRole: role,
                canManageRecruitment: canManageRecruitment);
        }

        private async Task LogoutAsync()
        {
            try
            {
                await new AuthServices().LogoutAsync();
            }
            catch (HttpRequestException)
            {
                ApiServices.SetBearerToken(null);
            }
            catch (AuthServices.ApiException)
            {
                ApiServices.SetBearerToken(null);
            }
            catch (TaskCanceledException)
            {
                ApiServices.SetBearerToken(null);
            }

            CompanyStudentNominationStore.ResetPreviewSession();
            ResetTo(CreateLoginViewModel());
        }

        private LoginViewModel CreateLoginViewModel()
        {
            var loginViewModel = new LoginViewModel(_authModel);
            loginViewModel.NavigationRequested += NavigateAuth;
            loginViewModel.LoginSucceeded += (_, eventArgs) => HandleLoginResult(eventArgs.Step);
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
