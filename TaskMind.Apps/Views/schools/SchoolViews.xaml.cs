using System.Windows.Controls;
using TaskMind.Apps.ViewModels.Schools;

namespace TaskMind.Apps.Views.Schools;

public partial class SchoolDashboardView : UserControl
{
    public SchoolDashboardView() => InitializeComponent();
}

public partial class SchoolOverviewView : UserControl
{
    public SchoolOverviewView() => InitializeComponent();
}

public partial class SchoolInformationView : UserControl
{
    public SchoolInformationView() => InitializeComponent();

    private async void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        if (DataContext is SchoolInformationViewModel viewModel)
            await viewModel.LoadAsync();
    }
}

public partial class SchoolDepartmentsView : UserControl
{
    public SchoolDepartmentsView() => InitializeComponent();
}

public partial class SchoolClassesView : UserControl
{
    public SchoolClassesView() => InitializeComponent();
}

public partial class SchoolScheduleView : UserControl
{
    public SchoolScheduleView()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            if (DataContext is SchoolScheduleViewModel viewModel)
                await viewModel.InitializeAsync();
        };
    }
}

public partial class SchoolNominationsView : UserControl
{
    public SchoolNominationsView()
    {
        InitializeComponent();
        Loaded += async (_, _) =>
        {
            if (DataContext is SchoolNominationsViewModel viewModel)
                await viewModel.InitializeAsync();
        };
    }
}

public partial class SchoolSubjectsView : UserControl
{
    public SchoolSubjectsView() => InitializeComponent();
}
