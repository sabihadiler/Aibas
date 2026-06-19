using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Animation;

namespace BankTooln.UI
{
    /// <summary>
    /// Interaction logic for SplashWindow.xaml
    /// </summary>
    public partial class SplashWindow : Window
    {
        public SplashWindow()
        {
            InitializeComponent();
        }

        public async Task FadeOutAndCloseAsync()
        {
            var fadeOutAnimation = new DoubleAnimation(0, TimeSpan.FromSeconds(0.6));
            var tcs = new TaskCompletionSource<bool>();
            
            fadeOutAnimation.Completed += (s, e) =>
            {
                Close();
                tcs.SetResult(true);
            };

            MainBorder.BeginAnimation(OpacityProperty, fadeOutAnimation);
            await tcs.Task;
        }

        private void InfoButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "https://www.linkedin.com/in/sabihanurdiler1/",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not open link: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
