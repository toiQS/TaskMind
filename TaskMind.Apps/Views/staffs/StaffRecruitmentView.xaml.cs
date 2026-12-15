using System.Windows.Controls;
using TaskMind.Apps.ViewModels.Staffs;

namespace TaskMind.Apps.Views.Staffs;

public partial class StaffRecruitmentView : UserControl
{
    public StaffRecruitmentView()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            if (DataContext is StaffRecruitmentViewModel viewModel)
                await viewModel.LoadAsync();
        };
    }
}
