using System.Windows;

namespace TaskMind.Apps.Views.Staffs;

public partial class StaffProjectDetailsWindow : Window
{
    public StaffProjectDetailsWindow() => InitializeComponent();

    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();
}
