using System.Windows.Controls;
using TaskMind.Apps.ViewModels.Users;

namespace TaskMind.Apps.Views.Users;

public partial class UserConversationsView : UserControl
{
    public UserConversationsView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is UserConversationsViewModel viewModel)
            await viewModel.InitializeAsync();
    }
}
