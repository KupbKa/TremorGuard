using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace TremorGuard.Services
{
    internal static class WindowThemeHelper
    {
        private const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;
        private const int DwmwaUseImmersiveDarkMode = 20;
        private const int DwmwaCaptionColor = 35;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static void ApplyTitleBarTheme(Window window, string themeMode)
        {
            if (window == null) return;

            IntPtr hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;

            bool isLight = string.Equals(themeMode, "Light", StringComparison.OrdinalIgnoreCase);
            int useDark = isLight ? 0 : 1;

            DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref useDark, sizeof(int));
            DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkModeBefore20H1, ref useDark, sizeof(int));

            // COLORREF использует порядок 0x00BBGGRR (применяется в Windows 11, в Windows 10 безопасно игнорируется)
            int captionColor = themeMode switch
            {
                "Light" => 0x00F6F4F3,        // #F3F4F6
                "HighContrast" => 0x00000000, // #000000
                _ => 0x001F1A18               // #181A1F
            };
            DwmSetWindowAttribute(hwnd, DwmwaCaptionColor, ref captionColor, sizeof(int));
        }
    }
}
