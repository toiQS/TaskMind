using System.Windows.Controls;
using TaskMind.Apps.ViewModels.Companies;

namespace TaskMind.Apps.Views.Companies;

public partial class CompanyStaffView : UserControl
{
    public CompanyStaffView()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            if (DataContext is CompanyStaffViewModel viewModel)
                await viewModel.LoadAsync();
        };
    }
}
