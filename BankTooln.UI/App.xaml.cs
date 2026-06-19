using System.Configuration;
using System.Data;
using System.Threading.Tasks;
using System.Windows;

namespace BankTooln.UI
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : System.Windows.Application
    {
        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Use explicit shutdown temporarily so the app doesn't exit when the splash closes
            ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var splash = new SplashWindow();
            splash.Show();

            // Wait 1 second
            await Task.Delay(1000);

            var main = new MainWindow();
            main.Show();

            // Set the main window and return to standard shutdown mode
            MainWindow = main;
            ShutdownMode = ShutdownMode.OnMainWindowClose;

            // Fade out the splash window and close it
            await splash.FadeOutAndCloseAsync();
        }
    }
}
