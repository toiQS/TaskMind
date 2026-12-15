using System.Windows.Controls;
using TaskMind.Apps.ViewModels.Schools;

namespace TaskMind.Apps.Views.Schools;

public partial class SchoolConversationsView : UserControl
{
    public SchoolConversationsView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is SchoolConversationsViewModel viewModel)
            await viewModel.InitializeAsync();
    }

    private async void OnConversationSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is SchoolConversationsViewModel viewModel)
            await viewModel.LoadSelectedConversationAsync();
    }
}
