using System.Windows.Controls;
using TaskMind.Apps.ViewModels.Teachers;

namespace TaskMind.Apps.Views.Teachers;

public partial class TeacherNominationsView : UserControl
{
    public TeacherNominationsView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is TeacherNominationsViewModel viewModel)
            await viewModel.InitializeAsync();
    }
}
