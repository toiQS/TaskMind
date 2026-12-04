using System.Windows;

namespace TaskMind.Apps.Views.Students;

public partial class StudentJobDetailsWindow : Window
{
    public StudentJobDetailsWindow()
    {
        InitializeComponent();
    }

    private void CloseWindow_Click(object sender, RoutedEventArgs e) => Close();
}
