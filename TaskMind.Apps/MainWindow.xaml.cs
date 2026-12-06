using System.IO;
using System.Windows;

namespace TaskMind.Apps
{
    public partial class MainWindow : Window
    {
        
        public MainWindow()
        {
            InitializeComponent();
            
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

        
    }
}