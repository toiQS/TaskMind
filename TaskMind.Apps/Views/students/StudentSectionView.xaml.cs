using System.Windows.Controls;
using System.Windows;
using TaskMind.Apps.ViewModels.Students;
using TaskMind.Apps.Views.Staffs;

namespace TaskMind.Apps.Views.Students;

public partial class StudentSectionView : UserControl
{
    public StudentSectionView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += (_, _) => SubscribeToExamRequests(DataContext as StudentSectionViewModel);
        Unloaded += (_, _) => SubscribeToExamRequests(null);
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e) =>
        SubscribeToExamRequests(IsLoaded ? e.NewValue as StudentSectionViewModel : null);

    private void SubscribeToExamRequests(StudentSectionViewModel? viewModel)
    {
        if (ReferenceEquals(_subscribedViewModel, viewModel))
            return;

        if (_subscribedViewModel is not null)
        {
            _subscribedViewModel.ExamOpenRequested -= OpenExam;
            _subscribedViewModel.ProjectDetailsRequested -= OpenProjectDetails;
            _subscribedViewModel.JobDetailsRequested -= OpenJobDetails;
        }
        _subscribedViewModel = viewModel;
        if (_subscribedViewModel is not null)
        {
            _subscribedViewModel.ExamOpenRequested += OpenExam;
            _subscribedViewModel.ProjectDetailsRequested += OpenProjectDetails;
            _subscribedViewModel.JobDetailsRequested += OpenJobDetails;
        }
    }

    private StudentSectionViewModel? _subscribedViewModel;

    private void OpenExam(StudentExam exam)
    {
        var viewModel = new StudentExamViewModel(exam);
        var window = new StudentExamWindow
        {
            DataContext = viewModel,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        if (Window.GetWindow(this) is { } owner)
            window.Owner = owner;
        viewModel.Submitted += window.Close;
        window.ShowDialog();

        if (exam.Status == "Đã nộp" && _subscribedViewModel is not null)
        {
            var item = _subscribedViewModel.Items.FirstOrDefault(candidate => candidate.Title == exam.Title);
            if (item is not null)
            {
                item.Status = exam.Status;
                item.ActionText = "Đã nộp";
                item.IsActionEnabled = false;
            }
        }
    }

    private void OpenProjectDetails(StudentProject project)
    {
        var window = new StaffProjectDetailsWindow
        {
            DataContext = StudentProjectWorkspaceFactory.GetOrCreate(project),
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        if (Window.GetWindow(this) is { } owner)
            window.Owner = owner;
        window.ShowDialog();

        var item = _subscribedViewModel?.Items.FirstOrDefault(candidate =>
            ReferenceEquals(candidate.ActionParameter, project));
        if (item is not null)
            item.Meta = $"{project.ProgressPercent}% · {project.UpdatedAt}";
    }

    private void OpenJobDetails(StudentJob job)
    {
        var window = new StudentJobDetailsWindow
        {
            DataContext = new StudentJobDetailsViewModel(job),
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        if (Window.GetWindow(this) is { } owner)
            window.Owner = owner;
        window.ShowDialog();
    }
}
