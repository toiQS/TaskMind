using System.Windows.Controls;
using TaskMind.Apps.ViewModels.Companies;

namespace TaskMind.Apps.Views.Companies;

public partial class CompanyInformationView : UserControl
{
    public CompanyInformationView()
    {
        InitializeComponent();
    }

    private async void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is CompanyInformationViewModel viewModel)
            await viewModel.LoadAsync();
    }
}
