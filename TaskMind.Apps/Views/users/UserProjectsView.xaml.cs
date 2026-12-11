using System.Windows;
using System.Windows.Controls;
using TaskMind.Apps.Models.Users;
using TaskMind.Apps.ViewModels.Users;

namespace TaskMind.Apps.Views.Users;

public partial class UserProjectsView : UserControl
{
    public UserProjectsView() => InitializeComponent();

    private void OpenProjectDetails_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: UserPersonalProject project } ||
            DataContext is not UserProjectsViewModel viewModel)
        {
            MessageBox.Show(
                Window.GetWindow(this),
                "Không thể xác định dự án cần mở. Vui lòng tải lại danh sách và thử lại.",
                "Lỗi mở dự án",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        UserPersonalProjectDetailsViewModel? detailsViewModel = null;
        try
        {
            var storedProject = viewModel.GetProjectDetails(project.Id);
            detailsViewModel = new UserPersonalProjectDetailsViewModel(storedProject);
            detailsViewModel.ProjectUpdated += viewModel.UpdateProjectDetails;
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
