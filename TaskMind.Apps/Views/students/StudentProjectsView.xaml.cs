using System.Windows.Controls;
using System.Windows;
using TaskMind.Apps.ViewModels.Students;
using TaskMind.Apps.Views.Staffs;

namespace TaskMind.Apps.Views.Students;

public partial class StudentProjectsView : UserControl
{
    private StudentProjectsViewModel? _subscribedViewModel;

    public StudentProjectsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => SubscribeToProjectRequests(DataContext as StudentProjectsViewModel);
        Unloaded += (_, _) => SubscribeToProjectRequests(null);
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e) =>
        SubscribeToProjectRequests(IsLoaded ? e.NewValue as StudentProjectsViewModel : null);

    private void SubscribeToProjectRequests(StudentProjectsViewModel? viewModel)
    {
        if (ReferenceEquals(_subscribedViewModel, viewModel))
            return;

        if (_subscribedViewModel is not null)
            _subscribedViewModel.ProjectDetailsRequested -= OpenProjectDetails;
        _subscribedViewModel = viewModel;
        if (_subscribedViewModel is not null)
            _subscribedViewModel.ProjectDetailsRequested += OpenProjectDetails;
    }

    private void OpenProjectDetails(StudentProject project)
    {
        var window = new StaffProjectDetailsWindow
        {
            DataContext = StudentProjectWorkspaceFactory.GetOrCreate(project),
            Owner = Window.GetWindow(this),
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        window.ShowDialog();
    }
}
