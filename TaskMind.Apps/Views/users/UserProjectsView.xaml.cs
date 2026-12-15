using System.Windows;
using System.Windows.Controls;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.ViewModels.Users;

namespace TaskMind.Apps.Views.Users;

public partial class UserProjectsView : UserControl
{
    private UserProjectsViewModel? _subscribedViewModel;

    public UserProjectsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) =>
        {
            SetProjectDetailsSubscription(DataContext as UserProjectsViewModel);
            if (DataContext is UserProjectsViewModel viewModel)
                viewModel.LoadProjectsCommand.Execute(null);
        };
        Unloaded += (_, _) => SetProjectDetailsSubscription(null);
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e) =>
        SetProjectDetailsSubscription(IsLoaded ? e.NewValue as UserProjectsViewModel : null);

    private void SetProjectDetailsSubscription(UserProjectsViewModel? viewModel)
    {
        if (ReferenceEquals(_subscribedViewModel, viewModel))
            return;

        if (_subscribedViewModel is not null)
            _subscribedViewModel.ProjectDetailsRequested -= OpenProjectDetails;
        _subscribedViewModel = viewModel;
        if (_subscribedViewModel is not null)
            _subscribedViewModel.ProjectDetailsRequested += OpenProjectDetails;
    }

    private async void OpenProjectDetails(UserPersonalProject project)
    {
        if (_subscribedViewModel is not { } viewModel)
            return;

        UserPersonalProjectDetailsViewModel? detailsViewModel = null;
        try
        {
            var storedProject = viewModel.GetProjectDetails(project.Id);
            detailsViewModel = new UserPersonalProjectDetailsViewModel(storedProject);
            detailsViewModel.ProjectUpdated += viewModel.UpdateProjectDetails;
            await detailsViewModel.InitializeAsync();
            var window = new UserPersonalProjectDetailsWindow
            {
                DataContext = detailsViewModel,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            if (Window.GetWindow(this) is { } owner)
                window.Owner = owner;

            window.ShowDialog();
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                Window.GetWindow(this),
                $"Không thể mở chi tiết dự án.\n\n{exception}",
                "Lỗi mở dự án",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            if (detailsViewModel is not null)
                detailsViewModel.ProjectUpdated -= viewModel.UpdateProjectDetails;
        }
    }
}
