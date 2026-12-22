using System;
using System.Linq;
using System.Threading;
using System.Windows;

namespace TremorGuard
{
    public partial class App : Application
    {
        private Mutex _instanceMutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            _instanceMutex = new Mutex(true, "TremorGuard_SingleInstance_Mutex", out bool createdNew);
            if (!createdNew)
            {
                var settings = new Services.SettingsService().Load();
                Services.LocalizationService.CurrentLanguage = settings.Language;
                MessageBox.Show(
                    Services.LocalizationService.T("AlreadyRunning"),
                    "TremorGuard",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                Shutdown();
                return;
            }

            bool startMinimized = e.Args.Any(a => string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase));
            var mainWindow = new MainWindow(startMinimized);
            MainWindow = mainWindow;

            if (!startMinimized)
            {
                mainWindow.Show();
            }
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _instanceMutex?.ReleaseMutex();
            _instanceMutex?.Dispose();
            base.OnExit(e);
        }
    }
}
