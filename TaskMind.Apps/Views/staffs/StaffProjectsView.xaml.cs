using System.Windows.Controls;
using TaskMind.Apps.Models.Staffs;
using TaskMind.Apps.ViewModels.Staffs;

namespace TaskMind.Apps.Views.Staffs;

public partial class StaffProjectsView : UserControl
{
    private StaffProjectsViewModel? _subscribedViewModel;

    public StaffProjectsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => SetProjectRequestSubscription(DataContext as StaffProjectsViewModel);
    }

    private void OnDataContextChanged(object sender, System.Windows.DependencyPropertyChangedEventArgs e)
    {
        SetProjectRequestSubscription(e.NewValue as StaffProjectsViewModel);
    }

    private void SetProjectRequestSubscription(StaffProjectsViewModel? viewModel)
    {
        if (ReferenceEquals(_subscribedViewModel, viewModel))
            return;

        if (_subscribedViewModel is not null)
            _subscribedViewModel.ProjectOpenRequested -= OpenProject;
        _subscribedViewModel = viewModel;
        if (_subscribedViewModel is not null)
            _subscribedViewModel.ProjectOpenRequested += OpenProject;
    }

    private void OpenProject(StaffProject project, StaffUserContext currentUser)
    {
        var detailsViewModel = new StaffProjectDetailsViewModel(project, currentUser);
        detailsViewModel.ProjectUpdated += updatedProject => _subscribedViewModel?.UpdateProject(updatedProject);
        var window = new StaffProjectDetailsWindow
        {
            DataContext = detailsViewModel,
            Owner = System.Windows.Window.GetWindow(this),
            WindowStartupLocation = System.Windows.WindowStartupLocation.CenterOwner
        };
        window.ShowDialog();
    }
}
