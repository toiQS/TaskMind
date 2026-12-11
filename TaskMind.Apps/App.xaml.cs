using System.Diagnostics;
using System.IO;
using System.Security;
using System.Windows;
using System.Windows.Threading;
using TaskMind.Apps.Utilities;

namespace TaskMind.Apps
{
    public partial class App : Application
    {
        public App()
        {
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        }

        private static void OnDispatcherUnhandledException(
            object sender,
            DispatcherUnhandledExceptionEventArgs e) =>
            LogUnhandledException("WPF Dispatcher unhandled exception", e.Exception);

        private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e) =>
            LogUnhandledException(
                $"AppDomain unhandled exception (terminating: {e.IsTerminating})",
                e.ExceptionObject);

        private static void LogUnhandledException(string source, object? exceptionObject)
        {
            var details = exceptionObject is Exception unhandledException
                ? unhandledException.ToString()
                : exceptionObject?.ToString() ?? "No exception details available.";
            var entry =
                $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}] {source}{Environment.NewLine}" +
                $"{details}{Environment.NewLine}{Environment.NewLine}";

            try
            {
                File.AppendAllText(Path.Combine(ViewModelBase.AppPath, "crash.log"), entry);
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or
                    SecurityException or ArgumentException or NotSupportedException)
            {
                Trace.WriteLine($"Unable to write crash log: {exception}");
            }
        }
    }
}
