using System.Windows.Controls;
using TaskMind.Apps.ViewModels.Teachers;

namespace TaskMind.Apps.Views.Teachers;

public partial class TeacherConversationsView : UserControl
{
    public TeacherConversationsView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is TeacherConversationsViewModel viewModel)
            await viewModel.InitializeAsync();
    }

    private async void OnConversationSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is TeacherConversationsViewModel viewModel)
            await viewModel.LoadSelectedConversationAsync();
    }
}
