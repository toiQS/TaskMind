using System.Windows.Controls;
using TaskMind.Apps.ViewModels.Companies;

namespace TaskMind.Apps.Views.Companies;

public partial class CompanyRecruitmentView : UserControl
{
    public CompanyRecruitmentView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is CompanyRecruitmentViewModel viewModel)
            await viewModel.InitializeAsync();
    }
}
