using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Web;

namespace TaskMind.Apps.Utilities
{
    public class ViewModelBase : INotifyPropertyChanged
    {
       
        public event PropertyChangedEventHandler? PropertyChanged;

        protected bool SetProperty<T>(
            ref T field, T value, [CallerMemberName] string propertyName = "")
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = "") =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        private string CheckEnviroment()
        {
            var pathApp = Directory.GetCurrentDirectory();

            for (int i = 0; i < 4; i++)
            {
                pathApp = Directory.GetParent(pathApp)!.FullName;
            }

            var ForderAppDatas = Path.Combine(pathApp, "AppDatas");
            if (!Directory.Exists(ForderAppDatas))
            {
                Directory.CreateDirectory(ForderAppDatas);
            }
            return ForderAppDatas;
        }

        public string AppPath => CheckEnviroment(); // Property to get the application path
    }
}
