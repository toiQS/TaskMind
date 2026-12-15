using System.Windows.Controls;
using TaskMind.Apps.ViewModels.Companies;

namespace TaskMind.Apps.Views.Companies;

public partial class CompanyConversationsView : UserControl
{
    public CompanyConversationsView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is CompanyConversationsViewModel viewModel)
            await viewModel.InitializeAsync();
    }

    private async void OnConversationSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is CompanyConversationsViewModel viewModel)
            await viewModel.LoadSelectedConversationAsync();
    }
}
