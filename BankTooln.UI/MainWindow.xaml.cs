using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace BankTooln.UI
{
    public partial class MainWindow : Window
    {
        private DispatcherTimer? _titleHoverTimer;

        public MainWindow()
        {
            InitializeComponent();
            InitializeTitleHoverTracking();
        }

        private void InitializeTitleHoverTracking()
        {
            _titleHoverTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _titleHoverTimer.Tick += TitleHoverTimer_Tick;
            _titleHoverTimer.Start();
        }

        private void TitleHoverTimer_Tick(object? sender, EventArgs e)
        {
            try
            {
                if (!IsActive)
                {
                    if (Title != "Aibas")
                    {
                        Title = "Aibas";
                    }
                    return;
                }

                // Get mouse position relative to the Window client area root
                Point pos = Mouse.GetPosition(this);

                // Y is negative when the mouse is over the title bar area
                // X is between 0 and 200 to cover the logo icon and the "Aibas" text next to it
                if (pos.Y < 0 && pos.Y >= -45 && pos.X >= 0 && pos.X <= 200)
                {
                    if (Title != "Sabiha Nur Diler")
                    {
                        Title = "Sabiha Nur Diler";
                    }
                }
                else
                {
                    if (Title != "Aibas")
                    {
                        Title = "Aibas";
                    }
                }
            }
            catch
            {
                // Prevent crashes from exceptional states
            }
        }
    }
}