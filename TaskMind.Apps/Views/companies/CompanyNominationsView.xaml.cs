using System.Windows.Controls;
using TaskMind.Apps.ViewModels.Companies;

namespace TaskMind.Apps.Views.Companies;

public partial class CompanyNominationsView : UserControl
{
    public CompanyNominationsView()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            if (DataContext is CompanyNominationsViewModel viewModel)
                await viewModel.InitializeAsync();
        };
    }
}
