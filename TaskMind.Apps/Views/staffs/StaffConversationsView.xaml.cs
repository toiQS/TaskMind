using System.Windows.Controls;
using TaskMind.Apps.ViewModels.Staffs;

namespace TaskMind.Apps.Views.Staffs;

public partial class StaffConversationsView : UserControl
{
    public StaffConversationsView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is StaffConversationsViewModel viewModel)
            await viewModel.InitializeAsync();
    }

    private async void OnConversationSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is StaffConversationsViewModel viewModel)
            await viewModel.LoadSelectedConversationAsync();
    }
}
