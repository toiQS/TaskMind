using System.Windows.Input;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps.ViewModels
{
    public sealed class NavigationViewModel : ViewModelBase
    {
        private object _currentView;
        private readonly Stack<object> _history = new();

        public NavigationViewModel()
        {
            var loginViewModel = new LoginViewModel();
            loginViewModel.LoginSucceeded += (_, _) =>
                NavigateTo(new RoleSelectionViewModel());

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
