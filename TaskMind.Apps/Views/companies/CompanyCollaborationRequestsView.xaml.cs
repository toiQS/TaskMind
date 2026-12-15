using System.Windows.Controls;
using TaskMind.Apps.ViewModels.Companies;

namespace TaskMind.Apps.Views.Companies;

public partial class CompanyCollaborationRequestsView : UserControl
{
    public CompanyCollaborationRequestsView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is CompanyCollaborationRequestsViewModel viewModel)
            await viewModel.InitializeAsync();
    }
}
