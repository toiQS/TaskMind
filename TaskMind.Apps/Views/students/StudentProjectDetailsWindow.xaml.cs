using System.Windows;

namespace TaskMind.Apps.Views.Students;

public partial class StudentProjectDetailsWindow : Window
{
    public StudentProjectDetailsWindow() => InitializeComponent();

    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();
}
