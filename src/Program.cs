using System;
using System.Threading;
using System.Windows;

namespace Tilex
{
    public class Program
    {
        private static Mutex _singleInstanceMutex;

        [STAThread]
        public static void Main(string[] args)
        {
            bool createdNew;
            _singleInstanceMutex = new Mutex(true, "Tilex_SingleInstance_Mutex_v1", out createdNew);
            if (!createdNew)
            {
                MessageBox.Show(
                    "Tilex is already running.\n\nPress Ctrl+Alt+L or double-click the Tilex icon in the system tray to open it.",
                    "Tilex",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            try
            {
                Win32.SetProcessDPIAware();
            }
            catch { }

            try
            {
                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                MainWindow window = new MainWindow();
                app.Run(window);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Tilex encountered an unexpected error:\n\n" + ex.ToString(),
                    "Tilex Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                if (_singleInstanceMutex != null)
                {
                    try { _singleInstanceMutex.ReleaseMutex(); } catch { }
                    _singleInstanceMutex.Dispose();
                }
            }
        }
    }
}
