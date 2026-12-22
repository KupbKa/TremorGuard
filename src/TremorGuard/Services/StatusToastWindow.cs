using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace TremorGuard.Services
{
    internal sealed class StatusToastWindow : Window
    {
        private static StatusToastWindow _current;

        private readonly Border _border;
        private readonly TextBlock _text;
        private readonly DispatcherTimer _hideTimer;

        private StatusToastWindow()
        {
            ShowActivated = false;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            IsHitTestVisible = false;
            ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.WidthAndHeight;

            _text = new TextBlock
            {
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 18,
                FontWeight = FontWeights.Bold
            };

            _border = new Border
            {
                CornerRadius = new CornerRadius(12),
                BorderThickness = new Thickness(2),
                Padding = new Thickness(22, 14, 22, 14),
                Opacity = 0.94,
                Child = _text
            };

            Content = _border;

            _hideTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1600) };
            _hideTimer.Tick += (_, _) =>
            {
                _hideTimer.Stop();
                Hide();
            };
        }

        public static void ShowStatus(bool active, string themeMode)
        {
            if (Application.Current == null) return;

            Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_current == null)
                {
                    _current = new StatusToastWindow();
                }

                _current.UpdateAndShow(active, themeMode);
            }));
        }

        private void UpdateAndShow(bool active, string themeMode)
        {
            bool isLight = string.Equals(themeMode, "Light", StringComparison.OrdinalIgnoreCase);

            _border.Background = isLight
                ? new SolidColorBrush(Color.FromRgb(255, 255, 255))
                : new SolidColorBrush(Color.FromRgb(24, 26, 31));

            Color accent = active
                ? (isLight ? Color.FromRgb(37, 99, 235) : Color.FromRgb(96, 165, 250))
                : (isLight ? Color.FromRgb(202, 138, 4) : Color.FromRgb(250, 204, 21));

            _border.BorderBrush = new SolidColorBrush(accent);
            _text.Foreground = new SolidColorBrush(accent);
            _text.Text = LocalizationService.T(active ? "StatusActive" : "StatusPaused");

            _hideTimer.Stop();
            Show();
            UpdateLayout();

            var wa = SystemParameters.WorkArea;
            Left = Math.Max(wa.Left, wa.Right - ActualWidth - 24);
            Top = Math.Max(wa.Top, wa.Bottom - ActualHeight - 24);

            _hideTimer.Start();
        }
    }
}
