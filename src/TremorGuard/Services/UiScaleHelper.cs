using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace TremorGuard.Services
{
    internal static class UiScaleHelper
    {
        public const double MinScale = 0.8;
        public const double MaxScale = 2.0;
        public const double ScaleStep = 0.1;

        public static double ClampScale(double scale)
        {
            double stepped = Math.Round(scale / ScaleStep) * ScaleStep;
            return Math.Max(MinScale, Math.Min(MaxScale, Math.Round(stepped, 2)));
        }

        public static double ComputeAutoScale(Window window)
        {
            var (physWidth, physHeight, dpiX, _) = GetScreenMetrics(window);

            // Учитываем физическое разрешение и уже применённый системный DPI Windows
            double target = 1.0;
            if (physHeight >= 2000 || physWidth >= 3600)
            {
                target = dpiX >= 1.5 ? 1.2 : 1.5;
            }
            else if (physHeight >= 1350 || physWidth >= 2400)
            {
                target = dpiX >= 1.25 ? 1.1 : 1.3;
            }
            else if (physHeight < 860)
            {
                target = 0.9;
            }

            return ClampScale(target);
        }

        public static void ApplyWindowBounds(
            Window window,
            double baseWidth,
            double baseHeight,
            double baseMinWidth,
            double baseMinHeight,
            double scale)
        {
            if (window == null) return;

            var workArea = GetWorkAreaDips(window);
            double maxW = Math.Max(420, workArea.Width - 16);
            double maxH = Math.Max(360, workArea.Height - 16);

            window.MaxWidth = workArea.Width;
            window.MaxHeight = workArea.Height;
            window.MinWidth = Math.Min(baseMinWidth, maxW);
            window.MinHeight = Math.Min(baseMinHeight, maxH);

            if (window.WindowState == WindowState.Maximized) return;

            double targetW = Math.Min(baseWidth * scale, maxW);
            double targetH = Math.Min(baseHeight * scale, maxH);

            window.Width = Math.Max(window.MinWidth, targetW);
            window.Height = Math.Max(window.MinHeight, targetH);

            if (window.IsLoaded)
            {
                if (window.Left + window.Width > workArea.Right)
                {
                    window.Left = Math.Max(workArea.Left, workArea.Right - window.Width);
                }
                if (window.Top + window.Height > workArea.Bottom)
                {
                    window.Top = Math.Max(workArea.Top, workArea.Bottom - window.Height);
                }
            }
        }

        private static (double PhysW, double PhysH, double DpiX, double DpiY) GetScreenMetrics(Window window)
        {
            double dpiX = 1.0;
            double dpiY = 1.0;

            if (window != null)
            {
                var dpi = VisualTreeHelper.GetDpi(window);
                dpiX = dpi.DpiScaleX;
                dpiY = dpi.DpiScaleY;
            }

            IntPtr hwnd = window != null ? new WindowInteropHelper(window).Handle : IntPtr.Zero;
            var screen = hwnd != IntPtr.Zero
                ? System.Windows.Forms.Screen.FromHandle(hwnd)
                : System.Windows.Forms.Screen.PrimaryScreen;

            return (screen.Bounds.Width, screen.Bounds.Height, dpiX, dpiY);
        }

        private static Rect GetWorkAreaDips(Window window)
        {
            double dpiX = 1.0;
            double dpiY = 1.0;
            if (window != null)
            {
                var dpi = VisualTreeHelper.GetDpi(window);
                dpiX = dpi.DpiScaleX;
                dpiY = dpi.DpiScaleY;
            }

            IntPtr hwnd = window != null ? new WindowInteropHelper(window).Handle : IntPtr.Zero;
            if (hwnd == IntPtr.Zero)
            {
                return SystemParameters.WorkArea;
            }

            var wa = System.Windows.Forms.Screen.FromHandle(hwnd).WorkingArea;
            return new Rect(wa.Left / dpiX, wa.Top / dpiY, wa.Width / dpiX, wa.Height / dpiY);
        }
    }
}
