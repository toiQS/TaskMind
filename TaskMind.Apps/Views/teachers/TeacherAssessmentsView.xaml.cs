using System.Windows;
using System.Windows.Controls;
using TaskMind.Apps.Models.Students;
using TaskMind.Apps.ViewModels.Students;
using TaskMind.Apps.ViewModels.Teachers;
using TaskMind.Apps.Views.Students;

namespace TaskMind.Apps.Views.Teachers;

public partial class TeacherAssessmentsView : UserControl
{
    private TeacherAssessmentManagementViewModel? _subscribedViewModel;

    public TeacherAssessmentsView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => SubscribeToProjectRequests(DataContext as TeacherAssessmentManagementViewModel);
        Unloaded += (_, _) => SubscribeToProjectRequests(null);
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e) =>
        SubscribeToProjectRequests(IsLoaded ? e.NewValue as TeacherAssessmentManagementViewModel : null);

    private void SubscribeToProjectRequests(TeacherAssessmentManagementViewModel? viewModel)
    {
        if (ReferenceEquals(_subscribedViewModel, viewModel))
            return;

        if (_subscribedViewModel is not null)
            _subscribedViewModel.StudentProjectDetailsRequested -= OpenStudentProjectDetails;
        _subscribedViewModel = viewModel;
        if (_subscribedViewModel is not null)
            _subscribedViewModel.StudentProjectDetailsRequested += OpenStudentProjectDetails;
    }

    private void OpenStudentProjectDetails(StudentProject project)
    {
        var window = new StudentProjectDetailsWindow
        {
            DataContext = new StudentProjectDetailsViewModel(
                project,
                isTeacherViewer: true,
                uploaderName: TeacherDashboardViewModel.PreviewTeacherName),
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        if (Window.GetWindow(this) is { } owner)
            window.Owner = owner;
        window.ShowDialog();
    }
}
