using System.Windows;

namespace TaskMind.Apps.Views.Users;

public partial class UserPersonalProjectDetailsWindow : Window
{
    public UserPersonalProjectDetailsWindow() => InitializeComponent();

    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();
}
